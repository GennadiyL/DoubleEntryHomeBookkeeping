using System.Data.Common;
using Business.Contracts.Services;
using Business.Contracts.Services.Currencies;
using Business.Models.Constants;
using Business.Models.Entities;
using Business.Models.Entities.Config;
using Business.Models.Entities.Synchronizations;
using DataAccess.Contracts;
using DataAccess.Contracts.Commands;
using DataAccess.Core.Entities;
using Exchange.Models.Setups;
using Exchange.Models.Synchronizations;
using Microsoft.Extensions.DependencyInjection;
using Shared.Contracts;
using Synchronization.Contracts.Adapters;
using Synchronization.Contracts.Adapters.Master;
using Synchronization.Contracts.Services;
using Synchronization.Contracts.Services.LocalSetups;
using Synchronization.Impl.Operations.LocalDataset;

namespace Synchronization.Impl.Services;

/// <summary>Manages installed Locals, retaining the original database until a validated replacement is ready.</summary>
internal sealed class LocalSetupService : ILocalSetupService
{
	private readonly IUnitOfWorkFactory _factory;
	private readonly IDatabaseFiles _files;
	private readonly ILocalSettings _settings;
	private readonly ICreateBackupCommand _backup;
	private readonly IInstallCandidateCommand _install;
	private readonly ISharedContext _shared;
	private readonly ICurrencyCatalogService _catalog;
	private readonly IValidateCandidateCommand _validator;
	private readonly IPrepareCandidateCommand _prepare;
	private readonly ICleanDataFilesCommand _clean;
	private readonly SynchronizationGate _gate;
	private readonly IServiceScopeFactory _scopes;
	private readonly ILocalDatasetOperation _localDataset;
	private readonly IMasterAdapter _masterAdapter;

	public LocalSetupService(
		IUnitOfWorkFactory factory,
		IDatabaseFiles files,
		ILocalSettings settings,
		ICreateBackupCommand backup,
		IInstallCandidateCommand install,
		ISharedContext shared,
		ICurrencyCatalogService catalog,
		IValidateCandidateCommand validator,
		IPrepareCandidateCommand prepare,
		ICleanDataFilesCommand clean,
		SynchronizationGate gate,
		IServiceScopeFactory scopes,
		ILocalDatasetOperation localDataset,
		IMasterAdapter masterAdapter)
	{
		_factory = factory;
		_files = files;
		_settings = settings;
		_backup = backup;
		_install = install;
		_shared = shared;
		_catalog = catalog;
		_validator = validator;
		_prepare = prepare;
		_clean = clean;
		_gate = gate;
		_scopes = scopes;
		_localDataset = localDataset;
		_masterAdapter = masterAdapter;
	}

	public async Task<LocalInfo?> GetCurrentLocal(CancellationToken cancellationToken = default)
	{
		cancellationToken.ThrowIfCancellationRequested();
		string? key = _settings.GetCurrentKey();
		return key is null ? null : await Inspect(key, cancellationToken);
	}

	public async Task<LocalDiscoveryInfo> GetLocals(CancellationToken cancellationToken = default)
	{
		List<UnavailableLocalInfo> unavailable = [];
		IReadOnlyList<LocalInfo> locals = await ReadLocals(cancellationToken, unavailable);
		return new LocalDiscoveryInfo { Locals = locals, Unavailable = unavailable };
	}

	private async Task<IReadOnlyList<LocalInfo>> ReadLocals(
		CancellationToken cancellationToken,
		List<UnavailableLocalInfo>? unavailable = null)
	{
		cancellationToken.ThrowIfCancellationRequested();
		List<LocalInfo> result = [];
		foreach (string key in _files.GetLocalKeys())
		{
			cancellationToken.ThrowIfCancellationRequested();
			LocalReadFailure reason = LocalReadFailure.InvalidOrIncompatible;
			try
			{
				if (await Inspect(key, cancellationToken, listed: true) is LocalInfo info)
				{
					result.Add(info);
					continue;
				}
			}
			catch (Exception error) when (unavailable is not null &&
				error is DbException or IOException or UnauthorizedAccessException)
			{
				cancellationToken.ThrowIfCancellationRequested();
				reason = error is UnauthorizedAccessException ? LocalReadFailure.AccessDenied : LocalReadFailure.ReadError;
				_shared.LogService.Warn("Skipping an inaccessible Local during discovery.", error);
			}
			unavailable?.Add(new UnavailableLocalInfo
			{
				LocalDatasetKey = key,
				FileName = Path.GetFileName(_files.GetLocalPath(key)),
				Reason = reason
			});
		}
		return result.OrderBy(row => row.DisplayName, StringComparer.OrdinalIgnoreCase).ToList();
	}

	private async Task<LocalInfo?> Inspect(string key, CancellationToken token, bool listed = false)
	{
		if (!_shared.FileService.Exists(_files.GetLocalPath(key)))
		{
			if (listed)
			{
				throw new FileNotFoundException("A listed Local is no longer accessible.");
			}
			return null;
		}
		try
		{
			ILocalUnitOfWork unit = _factory.CreateLocal(key);
			if (await unit.GetSchemaVersion(token) != StorageValues.SchemaVersion)
			{
				return null;
			}
			ICollection<LocalConfig> locals = await unit.LocalConfigRepo.GetAll(token);
			ICollection<SystemConfig> systems = await unit.SystemConfigRepo.GetAll(token);
			if (locals.Count != 1 || systems.Count != 1)
			{
				return null;
			}
			LocalConfig local = locals.Single();
			SystemConfig system = systems.Single();
			if (local.LocalDatasetKey != key ||
				string.IsNullOrWhiteSpace(local.DisplayName) ||
				local.LastLocalEdit == default ||
				!IsUsable(system))
			{
				return null;
			}
			return new LocalInfo
			{
				LocalDatasetKey = key,
				DisplayName = local.DisplayName,
				OwnerKey = system.OwnerKey,
				MasterDatasetKey = system.MasterDatasetKey
			};
		}
		catch (Exception error) when (error is InvalidDataException or FormatException or InvalidCastException)
		{
			return null;
		}
		finally
		{
			await _factory.CloseLocal(key);
		}
	}

	private static bool IsUsable(SystemConfig system)
	{
		if (system.BaseCurrencyId == Guid.Empty ||
			system.AmountPrecision is < 0 or > AppValues.MaxPrecision ||
			system.RatePrecision is < 0 or > AppValues.MaxPrecision ||
			system.CurrentRevision < 0)
		{
			return false;
		}
		if (system.MasterDatasetKey is null)
		{
			return system.OwnerKey is null && system.CurrentRevision == 0;
		}
		return !string.IsNullOrWhiteSpace(system.OwnerKey) &&
			Guid.TryParseExact(
				system.MasterDatasetKey,
				"D",
				out _);
	}

	public async Task OpenLocal(string localDatasetKey, CancellationToken cancellationToken = default)
	{
		using IDisposable operation = await _gate.Enter(cancellationToken);
		if (await Inspect(localDatasetKey, cancellationToken) is null)
		{
			throw new InvalidDataException("The selected Local is unavailable.");
		}
		cancellationToken.ThrowIfCancellationRequested();
		_settings.SetCurrentKey(localDatasetKey);
	}

	private LocalConfig Configuration(string key, string name, IReadOnlyList<LocalInfo> locals)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(name);
		name = name.Trim();
		if (locals.Any(row => string.Equals(row.DisplayName.Trim(), name, StringComparison.OrdinalIgnoreCase)))
		{
			throw new InvalidOperationException("A Local with this name already exists.");
		}
		return new LocalConfig
		{
			Id = Guid.NewGuid(), LocalDatasetKey = key, DisplayName = name, LastLocalEdit = _shared.DateTimeService.UtcNow
		};
	}

	public async Task<string> CreateLocal(CreateLocalParam param, CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(param);
		using IDisposable operation = await _gate.Enter(cancellationToken);
		if (param.AmountPrecision is < 0 or > AppValues.MaxPrecision ||
			param.RatePrecision is < 0 or > AppValues.MaxPrecision)
		{
			throw new ArgumentOutOfRangeException(nameof(param));
		}
		string key = Guid.NewGuid().ToString();
		LocalConfig local = Configuration(
			key,
			param.DisplayName,
			await ReadLocals(cancellationToken));
		CurrencyProfile profile = await _catalog.GetById(param.BaseCurrencyId, cancellationToken);
		string path = _files.GetCandidatePath(key);
		_shared.DirectoryService.CreateDirectory(Path.GetDirectoryName(path)!);
		try
		{
			_shared.FileService.Copy(Path.Combine(AppContext.BaseDirectory, "Assets", "dehb-template.db"), path);
			ICandidateUnitOfWork candidate = _factory.CreateCandidate(key);
			await _validator.Validate(candidate, cancellationToken);
			candidate.LocalConfigRepo.Add(local);
			await Initialize(candidate, param, profile, cancellationToken);
			await _install.InstallNewLocal(key, cancellationToken);
			return key;
		}
		finally
		{
			await _factory.CloseCandidate(key);
			_clean.CleanAll(path);
		}
	}

	public async Task<IReadOnlyList<MasterInfo>> GetMasters(string ownerKey, CancellationToken cancellationToken = default)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(ownerKey);
		IReadOnlyList<MasterPublicInfo> masters = await _masterAdapter.ListMasters(ownerKey, cancellationToken);
		IReadOnlyList<LocalInfo> locals = await ReadLocals(cancellationToken);
		return masters.Select(master => new MasterInfo
		{
			Master = master,
			MatchingLocal = locals.SingleOrDefault(
				row => row.OwnerKey == ownerKey && row.MasterDatasetKey == master.MasterDatasetKey)
		}).ToList();
	}

	public async Task CreateMaster(
		string localDatasetKey,
		string ownerKey,
		IProgress<SetupStage>? progress = null,
		CancellationToken cancellationToken = default)
	{
		using IDisposable operation = await _gate.Enter(cancellationToken);
		ArgumentException.ThrowIfNullOrWhiteSpace(ownerKey);
		LocalInfo? info = await Inspect(localDatasetKey, cancellationToken);
		if (info is null || info.MasterDatasetKey is not null)
		{
			throw new InvalidOperationException("A standalone Local is required.");
		}
		LocalConfig local;
		Stream snapshot;
		ILocalUnitOfWork unit = _factory.CreateLocal(localDatasetKey);
		try
		{
			local = (await unit.LocalConfigRepo.GetAll(cancellationToken)).Single();
			snapshot = await _backup.CreateBackup(unit, cancellationToken);
		}
		finally
		{
			await _factory.CloseLocal(localDatasetKey);
		}
		await using (snapshot)
		{
			progress?.Report(SetupStage.CreatingMaster);
			string master = await _masterAdapter.CreateMaster(ownerKey, new CreateMasterParam
			{
				LocalDatasetKey = localDatasetKey, Snapshot = snapshot
			}, cancellationToken);
			await Bootstrap(ownerKey, master, local, 0, true, progress, cancellationToken);
		}
	}

	public async Task<string> ConnectLocal(
		string ownerKey,
		string masterDatasetKey,
		string localName,
		IProgress<SetupStage>? progress = null,
		CancellationToken cancellationToken = default)
	{
		using IDisposable operation = await _gate.Enter(cancellationToken);
		ArgumentException.ThrowIfNullOrWhiteSpace(ownerKey);
		ArgumentException.ThrowIfNullOrWhiteSpace(masterDatasetKey);
		IReadOnlyList<LocalInfo> locals = await ReadLocals(cancellationToken);
		LocalInfo? existing = locals.SingleOrDefault(row => row.OwnerKey == ownerKey && row.MasterDatasetKey == masterDatasetKey);
		if (existing is not null)
		{
			return existing.LocalDatasetKey;
		}
		string key = Guid.NewGuid().ToString();
		LocalConfig local = Configuration(key, localName, locals);
		progress?.Report(SetupStage.RegisteringLocal);
		long revision = await _masterAdapter.RegisterLocal(ownerKey, masterDatasetKey, key, cancellationToken);
		await Bootstrap(ownerKey, masterDatasetKey, local, revision, false, progress, cancellationToken);
		return key;
	}

	private async Task Bootstrap(
		string owner,
		string master,
		LocalConfig local,
		long minimum,
		bool replace,
		IProgress<SetupStage>? progress,
		CancellationToken token)
	{
		string key = local.LocalDatasetKey;
		string path = _files.GetCandidatePath(key);
		progress?.Report(SetupStage.Downloading);
		DownloadResponse response = await _masterAdapter.Download(owner, new DownloadRequest
		{
			MasterDatasetKey = master, LocalDatasetKey = key, MinimumRevision = minimum
		}, token);
		await using Stream content = response.Content;
		_shared.DirectoryService.CreateDirectory(Path.GetDirectoryName(path)!);
		_clean.CleanAll(path);
		try
		{
			await using (FileStream destination = _shared.FileService.Open(path, FileMode.CreateNew, FileAccess.Write, FileShare.None))
			{
				await content.CopyToAsync(destination, token);
			}
			progress?.Report(SetupStage.PreparingLocal);
			ICandidateUnitOfWork candidate = _factory.CreateCandidate(key);
			await _validator.Validate(candidate, token);
			SystemConfig system = (await candidate.SystemConfigRepo.GetAll(token)).Single();
			if (!IsUsable(system) ||
				system.OwnerKey != owner ||
				system.MasterDatasetKey != master ||
				system.CurrentRevision != response.Revision ||
				response.Revision < minimum ||
				(replace && response.Revision != 0))
			{
				throw new InvalidDataException("The downloaded publication does not match the request.");
			}
			if (replace)
			{
				local = await ReadCurrentSettings(
					local,
					system,
					token);
			}
			SyncContainer baseline = new SyncContainer
			{
				FormatVersion = SyncContainer.CurrentFormatVersion, SchemaVersion = 1,
				LocalDatasetKey = key, MasterDatasetKey = master, Revision = response.Revision
			};
			await using (IUnitOfWorkTransaction transaction = await candidate.BeginTransaction(token))
			{
				await _prepare.Prepare(
					candidate,
					local,
					new LocalJson { Json = _shared.JsonService.Serialize(baseline) },
					token);
				await candidate.CommitTransaction(transaction, token);
			}
			progress?.Report(SetupStage.InstallingLocal);
			if (replace)
			{
				await _install.InstallAfterPublication(
					key,
					local.LastLocalEdit,
					token);
			}
			else
			{
				await _install.InstallNewLocal(key, token);
			}
		}
		finally
		{
			await _factory.CloseCandidate(key);
			_clean.CleanAll(path);
		}
		try
		{
			progress?.Report(SetupStage.Acknowledging);
			await _masterAdapter.Acknowledge(owner, new AcknowledgeRequest
			{
				MasterDatasetKey = master, LocalDatasetKey = key, InstalledRevision = response.Revision
			}, token);
		}
		catch (Exception error)
		{
			_shared.LogService.Error("Installation committed. Synchronize will retry acknowledgement.", error);
		}
	}

	private async Task<LocalConfig> ReadCurrentSettings(
		LocalConfig submitted,
		SystemConfig downloaded,
		CancellationToken token)
	{
		string key = submitted.LocalDatasetKey;
		ILocalUnitOfWork unit = _factory.CreateLocal(key);
		try
		{
			LocalConfig current = (await unit.LocalConfigRepo.GetAll(token)).Single();
			if (current.Id != submitted.Id ||
				current.LocalDatasetKey != key ||
				current.LastLocalEdit != submitted.LastLocalEdit)
			{
				throw new InvalidOperationException("The Local changed during publication.");
			}
			SystemConfig system = (await unit.SystemConfigRepo.GetAll(token)).Single();
			if (system.BaseCurrencyId != downloaded.BaseCurrencyId ||
				system.AmountPrecision != downloaded.AmountPrecision ||
				system.RatePrecision != downloaded.RatePrecision)
			{
				throw new InvalidDataException("The published settings differ from the originating Local.");
			}
			return current;
		}
		finally
		{
			await _factory.CloseLocal(key);
		}
	}

	public async Task DeleteMaster(
		string ownerKey,
		string masterDatasetKey,
		CancellationToken cancellationToken = default)
	{
		using IDisposable operation = await _gate.Enter(cancellationToken);
		ArgumentException.ThrowIfNullOrWhiteSpace(ownerKey);
		ArgumentException.ThrowIfNullOrWhiteSpace(masterDatasetKey);
		LocalInfo? match = (await ReadLocals(cancellationToken)).SingleOrDefault(
			row => row.OwnerKey == ownerKey && row.MasterDatasetKey == masterDatasetKey);
		await _masterAdapter.DeleteMaster(ownerKey, masterDatasetKey, cancellationToken);
		if (match is not null)
		{
			await _localDataset.Detach(match.LocalDatasetKey, CancellationToken.None);
		}
	}

	public async Task DisconnectLocal(string localDatasetKey, CancellationToken cancellationToken = default)
	{
		using IDisposable operation = await _gate.Enter(cancellationToken);
		LocalInfo info = await Inspect(localDatasetKey, cancellationToken) ?? throw new InvalidDataException("Local unavailable.");
		if (info.MasterDatasetKey is null)
		{
			return;
		}
		await _localDataset.Detach(localDatasetKey, cancellationToken);
		_ = NotifyOnce(_scopes, info);
	}

	private static async Task NotifyOnce(IServiceScopeFactory scopes, LocalInfo former)
	{
		// The operation may outlive the caller. Never retain its adapter or cancellation token.
		await using AsyncServiceScope scope = scopes.CreateAsyncScope();
		try
		{
			IMasterAdapter remote = scope.ServiceProvider.GetRequiredService<IMasterAdapter>();
			await remote.UnregisterLocal(
				former.OwnerKey!,
				former.MasterDatasetKey!,
				former.LocalDatasetKey);
		}
		catch (Exception error)
		{
			scope.ServiceProvider.GetRequiredService<ISharedContext>().LogService.Error(
				"Local disconnected. Registration will expire on the Master.", error);
		}
	}

	private static async Task Initialize(
		IAppUnitOfWork unit,
		CreateLocalParam param,
		CurrencyProfile profile,
		CancellationToken token)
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
			Id = Guid.NewGuid(), BaseCurrencyId = profile.Id,
			AmountPrecision = param.AmountPrecision, RatePrecision = param.RatePrecision
		});
		await unit.SaveChanges(token);
	}
}
