using Business.Contracts.Services;
using Business.Contracts.Services.Currencies;
using Business.Models.Constants;
using Business.Models.Entities;
using Business.Models.Entities.Config;
using Business.Models.Entities.Synchronizations;
using Business.Models.Exceptions;
using DataAccess.Contracts;
using DataAccess.Contracts.Commands;
using Exchange.Models.Setups;
using Master.Contracts.Services;
using Master.Impl.Operations.MasterStorage;
using Shared.Contracts;
using Shared.Contracts.Storage;

namespace Master.Impl.Services;

/// <summary>
/// Creates a Master from the deployment template and registers Local copies.
/// Each mutation holds the same dataset lock as synchronization.
/// A scoped working database isolates initialization from publication.
/// Creation retries compare immutable settings on the published Master.
/// Registration is idempotent and preserves the business revision.
/// The SQLite backup used for registration replaces only the main object.
/// Download and acknowledgement remain separate Master operations.
/// </summary>
[Obsolete("Migrate setup operations to IMasterAdministrationService.")]
internal sealed class MasterSetupService : IMasterSetupService
{
	private readonly ISharedContext _shared;
	private readonly IUnitOfWorkFactory _factory;
	private readonly IMasterStorageOperation _storage;
	private readonly IStorageLockFactory _locks;
	private readonly ICreateSnapshotCommand _backup;
	private readonly ICurrencyCatalogService _catalog;

	public MasterSetupService(
		ISharedContext shared,
		IUnitOfWorkFactory factory,
		IMasterStorageOperation storage,
		IStorageLockFactory locks,
		ICreateSnapshotCommand backup,
		ICurrencyCatalogService catalog)
	{
		_shared = shared;
		_factory = factory;
		_storage = storage;
		_locks = locks;
		_backup = backup;
		_catalog = catalog;
	}

	public Task<IReadOnlyList<MasterInfo>> GetMasters(CancellationToken cancellationToken = default) =>
		_storage.GetMasters(cancellationToken);

	public async Task CreateMaster(CreateMasterParam param, CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(param);
		cancellationToken.ThrowIfCancellationRequested();
		if (param.AmountPrecision is < 0 or > 4 || param.RatePrecision is < 0 or > 4)
		{
			throw new ArgumentOutOfRangeException(nameof(param), "Precision must be between zero and four.");
		}
		string key = Key(param.MasterId);
		CurrencyProfile profile = await _catalog.GetById(param.BaseCurrencyId, cancellationToken);
		await using IStorageLock access = await Acquire(key, cancellationToken);
		using CancellationTokenSource linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, access.CancellationToken);
		CancellationToken token = linked.Token;
		string directory = WorkingDirectory(key);
		string file = Path.Combine(directory, StorageValues.MasterFileName);
		try
		{
			if (await _storage.Exists(key, access, token))
			{
				SystemConfig existing = await Download(key, file, access, token);
				if (existing.BaseCurrencyId != param.BaseCurrencyId || existing.AmountPrecision != param.AmountPrecision ||
					existing.RatePrecision != param.RatePrecision)
				{
					throw new InvalidOperationException("The selected Master already exists with different settings.");
				}
				return;
			}
			_shared.DirectoryService.CreateDirectory(directory);
			string template = Path.Combine(AppContext.BaseDirectory, "Assets", "dehb-template.db");
			await using (FileStream source = _shared.FileService.OpenRead(template))
			await using (FileStream destination = _shared.FileService.Open(file, FileMode.CreateNew, FileAccess.Write, FileShare.None))
			{
				await source.CopyToAsync(destination, token);
			}
			IMasterUnitOfWork unit = _factory.CreateMaster(key);
			await CheckSchema(unit, token);
			await Initialize(unit, key, param, profile, token);
			await _factory.CloseMaster(key);
			await _storage.PublishNew(key, file, access, token);
		}
		finally
		{
			await _factory.CloseMaster(key);
			_storage.Close(directory);
		}
	}

	public async Task<long> RegisterLocal(string masterId, string localDatasetKey, CancellationToken cancellationToken = default)
	{
		string key = Key(masterId);
		string local = Key(localDatasetKey);
		await using IStorageLock access = await Acquire(key, cancellationToken);
		using CancellationTokenSource linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, access.CancellationToken);
		CancellationToken token = linked.Token;
		string directory = WorkingDirectory(key);
		try
		{
			SystemConfig config = await Download(key, Path.Combine(directory, StorageValues.MasterFileName), access, token);
			IMasterUnitOfWork unit = _factory.CreateMaster(key);
			if (await unit.LocalRegistrationRepo.GetByLocalDatasetKey(local, token) is null)
			{
				unit.LocalRegistrationRepo.Add(new LocalRegistration
				{
					Id = Guid.NewGuid(),
					LocalDatasetKey = local,
					Registered = _shared.DateTimeService.UtcNow
				});
				await unit.SaveChanges(token);
				await _backup.CreateSnapshot(key, token);
				token.ThrowIfCancellationRequested();
				await _storage.UploadMaster(
					key,
					Path.Combine(directory, MasterStorageNames.SnapshotFile(config.CurrentRevision)),
					access,
					CancellationToken.None);
			}
			return config.CurrentRevision;
		}
		finally
		{
			await _factory.CloseMaster(key);
			_storage.Close(directory);
		}
	}

	private static string Key(string id)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(id);
		return id;
	}

	private string WorkingDirectory(string key) =>
		Path.Combine(_shared.ConfigurationService.GetTempDirectory(), MasterStorageNames.Directory(key));

	private async Task<IStorageLock> Acquire(string key, CancellationToken token) =>
		await _locks.TryAcquire(MasterStorageNames.MasterRelativePath(key), token) ?? throw new MasterBusyException();

	private static async Task CheckSchema(IMasterUnitOfWork unit, CancellationToken token)
	{
		int actual = await unit.GetSchemaVersion(token);
		if (actual != StorageValues.SchemaVersion)
		{
			throw new IncompatibleSchemaException(StorageValues.SchemaVersion, actual);
		}
	}

	private async Task<SystemConfig> Download(string key, string file, IStorageLock access, CancellationToken token)
	{
		await _storage.DownloadMaster(key, file, access, token);
		IMasterUnitOfWork unit = _factory.CreateMaster(key);
		await CheckSchema(unit, token);
		SystemConfig config = (await unit.SystemConfigRepo.GetAll(token)).Single();
		if (config.MasterDatasetKey != key || config.CurrentRevision < 0)
		{
			throw new InvalidDataException("Invalid Master identity or revision.");
		}
		return config;
	}

	private static async Task Initialize(IMasterUnitOfWork unit, string key, CreateMasterParam param, CurrencyProfile profile, CancellationToken token)
	{
		Currency currency = new()
		{
			Id = profile.Id, Name = profile.Code, Code = profile.Code, Symbol = profile.Symbol,
			EnglishName = profile.EnglishName, IsFavorite = true, EditRevision = 0
		};
		unit.CurrencyRepo.Add(currency);
		unit.CurrencyRateRepo.Add(new CurrencyRate
		{
			Id = EntitiesIds.InitialRateId, CurrencyId = profile.Id, Currency = currency,
			Date = AppValues.InitialDate, Rate = 1m, EditRevision = 0
		});
		unit.AccountRepo.Add(new Account
		{
			Id = EntitiesIds.BalancingAccountId, GroupId = RootsIds.AccountGroupId, Name = "Rebalancing",
			CurrencyId = profile.Id, Currency = currency, IsFavorite = true, EditRevision = 0
		});
		unit.SystemConfigRepo.Add(new SystemConfig
		{
			Id = Guid.NewGuid(), MasterDatasetKey = key, BaseCurrencyId = profile.Id,
			AmountPrecision = param.AmountPrecision, RatePrecision = param.RatePrecision
		});
		await unit.SaveChanges(token);
	}
}
