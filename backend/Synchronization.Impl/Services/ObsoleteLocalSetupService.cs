using Business.Models.Constants;
using Business.Models.Entities.Config;
using Business.Models.Exceptions;
using DataAccess.Contracts;
using Exchange.Models.Setups;
using Microsoft.Extensions.Configuration;
using Shared.Contracts;
using Synchronization.Contracts.Adapters;
using Synchronization.Contracts.Adapters.Master;
using Synchronization.Contracts.Services;
using Synchronization.Contracts.Services.Setups;
using Synchronization.Impl.Operations.Download;

namespace Synchronization.Impl.Services;

/// <summary>
/// Checks one installation and coordinates its initial download.
/// A missing file and a damaged configuration allow Setup.
/// Access failures and unsupported schemas preserve the existing database.
/// The caller supplies one Local identity throughout a Setup session.
/// The Master identity is generated separately for every creation.
/// Installation is followed by acknowledgement of the downloaded revision.
/// Rechecking startup after a failure distinguishes installation from recovery.
/// </summary>
[Obsolete("Use Synchronization.Contracts.Services.Databases.ILocalSetupService.")]
internal sealed class ObsoleteLocalSetupService : ILocalSetupService
{
	private readonly string _directory;
	private readonly IUnitOfWorkFactory _factory;
	private readonly IObsoleteMasterAdapter _obsoleteMaster;
	private readonly IDownloadOperation _download;
	private readonly ISharedContext _shared;

	public ObsoleteLocalSetupService(
		IUnitOfWorkFactory factory,
		IObsoleteMasterAdapter obsoleteMaster,
		IDownloadOperation download,
		ISharedContext shared,
		IConfiguration configuration)
	{
		_factory = factory;
		_obsoleteMaster = obsoleteMaster;
		_download = download;
		_shared = shared;
		_directory = Path.GetFullPath(configuration[StorageValues.LocalDirectoryConfigurationKey]
			?? throw new InvalidOperationException("DataAccess:LocalDirectory is required."));
	}

	public async Task<StartupState> GetStartupState(CancellationToken cancellationToken = default)
	{
		cancellationToken.ThrowIfCancellationRequested();
		string path = Path.Combine(_directory, StorageValues.LocalFileName);
		try
		{
			await using FileStream file = _shared.FileService.Open(path, FileMode.Open, FileAccess.ReadWrite, FileShare.ReadWrite);
			if (file.Length < 100)
			{
				return StartupState.LocalCorrupted;
			}
		}
		catch (FileNotFoundException)
		{
			return StartupState.LocalMissing;
		}
		catch (DirectoryNotFoundException)
		{
			return StartupState.LocalMissing;
		}

		try
		{
			ILocalUnitOfWork unit = _factory.CreateLocal();
			int version = await unit.GetSchemaVersion(cancellationToken);
			if (version != StorageValues.SchemaVersion)
			{
				throw new IncompatibleSchemaException(StorageValues.SchemaVersion, version);
			}
			ICollection<SystemConfig> system = await unit.SystemConfigRepo.GetAll(cancellationToken);
			ICollection<LocalConfig> local = await unit.LocalConfigRepo.GetAll(cancellationToken);
			if (system.Count != 1 || local.Count != 1)
			{
				return StartupState.LocalCorrupted;
			}
			SystemConfig config = system.Single();
			bool validMaster = config.MasterDatasetKey is null
				? config.OwnerKey is null
				: !string.IsNullOrWhiteSpace(config.MasterDatasetKey);
			return validMaster && (config.OwnerKey is null || !string.IsNullOrWhiteSpace(config.OwnerKey)) &&
				!string.IsNullOrWhiteSpace(local.Single().LocalDatasetKey)
				? StartupState.LocalAvailable : StartupState.LocalCorrupted;
		}
		catch (Exception error) when (error is InvalidDataException or FormatException or InvalidCastException)
		{
			return StartupState.LocalCorrupted;
		}
		finally
		{
			await _factory.CloseLocal();
		}
	}

	public Task<IReadOnlyList<MasterInfo>> GetMasters(CancellationToken cancellationToken = default) =>
		_obsoleteMaster.GetMasters(cancellationToken);

	public Task Create(CreateLocalParam param, CancellationToken cancellationToken = default) =>
		CreateCore(param, null, cancellationToken);

	public Task Create(CreateLocalParam param, IProgress<SetupStage> progress, CancellationToken cancellationToken = default) =>
		CreateCore(param, progress, cancellationToken);

	private async Task CreateCore(CreateLocalParam param, IProgress<SetupStage>? progress, CancellationToken token)
	{
		ArgumentNullException.ThrowIfNull(param);
		if (param.BaseCurrencyId == Guid.Empty || string.IsNullOrWhiteSpace(param.LocalDatasetKey) ||
			param.AmountPrecision is < 0 or > 4 || param.RatePrecision is < 0 or > 4)
		{
			throw new ArgumentException("Supply valid currency, Local identity and precisions.", nameof(param));
		}
		await CheckSetup(token);
		string masterId = Guid.NewGuid().ToString("D");
		progress?.Report(SetupStage.CreatingMaster);
		await _obsoleteMaster.CreateMaster(new CreateMasterParam
		{
			MasterId = masterId, BaseCurrencyId = param.BaseCurrencyId,
			AmountPrecision = param.AmountPrecision, RatePrecision = param.RatePrecision
		}, token);
		await Install(masterId, param.LocalDatasetKey, progress, token);
	}

	public Task Connect(string masterId, string localDatasetKey, CancellationToken cancellationToken = default) =>
		ConnectCore(masterId, localDatasetKey, null, cancellationToken);

	public Task Connect(string masterId, string localDatasetKey, IProgress<SetupStage> progress,
		CancellationToken cancellationToken = default) =>
		ConnectCore(masterId, localDatasetKey, progress, cancellationToken);

	private async Task ConnectCore(string masterId, string localDatasetKey, IProgress<SetupStage>? progress, CancellationToken token)
	{
		if (string.IsNullOrWhiteSpace(masterId) || string.IsNullOrWhiteSpace(localDatasetKey))
		{
			throw new ArgumentException("Master and Local identities are required.");
		}
		await CheckSetup(token);
		await Install(masterId, localDatasetKey, progress, token);
	}

	private async Task<StartupState> CheckSetup(CancellationToken token)
	{
		StartupState state = await GetStartupState(token);
		if (state == StartupState.LocalAvailable)
		{
			throw new InvalidOperationException("This installation already has a Local database.");
		}
		return state;
	}

	private async Task Install(string masterId, string localDatasetKey, IProgress<SetupStage>? progress, CancellationToken token)
	{
		token.ThrowIfCancellationRequested();
		progress?.Report(SetupStage.RegisteringLocal);
		long minimum = await _obsoleteMaster.RegisterLocal(masterId, localDatasetKey, token);
		token.ThrowIfCancellationRequested();
		_shared.DirectoryService.CreateDirectory(_directory);
		DownloadRequest request = new()
		{
			MasterDatasetKey = masterId, LocalDatasetKey = localDatasetKey, MinimumRevision = minimum
		};
		long installed = await _download.RunInitial(request, CheckSetup, progress, token);
		progress?.Report(SetupStage.Acknowledging);
		AcknowledgeResponse receipt = await _obsoleteMaster.Acknowledge(new AcknowledgeRequest
		{
			MasterDatasetKey = request.MasterDatasetKey, LocalDatasetKey = request.LocalDatasetKey, InstalledRevision = installed
		}, CancellationToken.None);
		if (!receipt.IsSuccess)
		{
			throw new InvalidOperationException("The installed Local database was not acknowledged.");
		}
	}
}
