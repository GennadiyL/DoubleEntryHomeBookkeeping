using Exchange.Models.Databases;
using DatabaseAdapter = Synchronization.Contracts.Adapters.Databases.IMasterAdapter;
using Synchronization.Contracts.Services.Setups;
using Business.Models.Constants;
using Business.Models.Entities;
using Business.Models.Entities.Config;
using Business.Models.Entities.Synchronizations;
using Business.Models.Exceptions;
using DataAccess.Contracts;
using DataAccess.Contracts.Commands;
using DataAccess.Core.Entities;
using Microsoft.Extensions.Configuration;
using Shared.Contracts;
using Synchronization.Contracts.Adapters;
using Synchronization.Contracts.Adapters.Master;
using Exchange.Models.Synchronizations;
using Synchronization.Contracts.Services.Synchronizations;

namespace Synchronization.Impl.Operations.Download;

/// <summary>
/// Downloads and prepares a consistent Master snapshot outside the active database.
/// Validates dataset identity, immutable settings and the actual snapshot revision.
/// Preserves Local configuration and the saved synchronization container in the candidate.
/// Rebuilds cumulative amounts before activation.
/// Confirmed batches are removed and the installed revision is written into the candidate.
/// Atomic file replacement installs prepared data and recovery state together.
/// Cancellation before activation leaves the existing Local database intact.
/// Temporary files are owned by this operation and cleaned after connections close.
/// </summary>
internal sealed class DownloadOperation : IDownloadOperation
{
	private readonly ISharedContext _shared;
	private readonly IUnitOfWorkFactory _factory;
	private readonly DatabaseAdapter? _adapter;
	private readonly IDatabaseFiles? _files;
	private readonly IObsoleteMasterAdapter? _master;
	private readonly IPrepareCandidateCommand _prepareCandidate;
	private readonly IValidateCandidateCommand _validateCandidate;
	private readonly IInstallCandidateCommand _installCandidate;
	private readonly ICleanDataFilesCommand _cleanDataFiles;
	private readonly string _candidatePath;

	public DownloadOperation(
		ISharedContext shared,
		IUnitOfWorkFactory factory,
		IPrepareCandidateCommand prepareCandidate,
		IValidateCandidateCommand validateCandidate,
		IInstallCandidateCommand installCandidate,
		IConfiguration configuration,
		ICleanDataFilesCommand cleanDataFiles,
		IObsoleteMasterAdapter? master = null,
		DatabaseAdapter? adapter = null,
		IDatabaseFiles? files = null)
	{
		_cleanDataFiles = cleanDataFiles;
		_adapter = adapter;
		_files = files;
		_shared = shared;
		_factory = factory;
		_master = master;
		_prepareCandidate = prepareCandidate;
		_validateCandidate = validateCandidate;
		_installCandidate = installCandidate;
		_candidatePath = Path.Combine(
			Path.GetFullPath(configuration[StorageValues.LocalDirectoryConfigurationKey]
				?? throw new InvalidOperationException("Configuration 'DataAccess:LocalDirectory' is required.")),
			StorageValues.CandidateFileName);
	}

	public async Task<long> Run(
		DownloadRequest command,
		SyncContainer pending,
		IProgress<SynchronizationStage>? progress,
		CancellationToken cancellationToken = default)
		=> await Transfer(command, pending, progress, null, null, cancellationToken);

	[Obsolete("Use ILocalSetupService.CreateLocal or ConnectLocal in the Databases namespace.")]
	public Task<long> RunInitial(
		DownloadRequest command,
		Func<CancellationToken, Task<StartupState>> check,
		IProgress<SetupStage>? progress,
		CancellationToken cancellationToken) =>
		Transfer(command, null, null, check, progress, cancellationToken);

	private async Task<long> Transfer(DownloadRequest command, SyncContainer? pending,
		IProgress<SynchronizationStage>? progress, Func<CancellationToken, Task<StartupState>>? check,
		IProgress<SetupStage>? setup, CancellationToken cancellationToken)
	{
		progress?.Report(SynchronizationStage.DownloadingSnapshot);
		setup?.Report(SetupStage.Downloading);
		await _factory.CloseCandidate();
		string? owner = pending is null ? null :
			(await _factory.CreateLocal().SystemConfigRepo.GetAll(cancellationToken)).Single().OwnerKey;
		string path = owner is null ? _candidatePath : _files!.GetCandidatePath(command.LocalDatasetKey);
		_cleanDataFiles.CleanAll(path);
		DownloadResponse response = owner is null
			? await _master!.Download(command, cancellationToken)
			: await _adapter!.Download(owner, command, cancellationToken);
		await using Stream content = response.Content;
		if (response.Revision < command.MinimumRevision)
		{
			throw new InvalidSyncBatchException("Downloaded revision is below the required minimum.");
		}

		try
		{
			await using (Stream destination = _shared.FileService.Open(path, new FileStreamOptions
			{
				Mode = FileMode.CreateNew,
				Access = FileAccess.Write,
				Share = FileShare.None,
				Options = FileOptions.Asynchronous
			}))
			{
				await content.CopyToAsync(destination, cancellationToken);
				await destination.FlushAsync(cancellationToken);
			}
			progress?.Report(SynchronizationStage.PreparingLocalData);
			setup?.Report(SetupStage.PreparingLocal);
			ICandidateUnitOfWork candidate = _factory.CreateCandidate();
			await _validateCandidate.Validate(candidate, cancellationToken);
			await Prepare(
				candidate,
				command,
				response.Revision,
				pending,
				cancellationToken);
			if (check is null)
			{
				progress?.Report(SynchronizationStage.InstallingLocalData);
				await _installCandidate.InstallAfterSynchronization(cancellationToken);
			}
			else
			{
				StartupState state = await check(cancellationToken);
				cancellationToken.ThrowIfCancellationRequested();
				setup?.Report(SetupStage.InstallingLocal);
				await _installCandidate.InstallInitial(state == StartupState.LocalCorrupted);
			}
			return response.Revision;
		}
		finally
		{
			await _factory.CloseCandidate();
			_cleanDataFiles.CleanAll(path);
		}
	}

	private async Task Prepare(
		ICandidateUnitOfWork candidate,
		DownloadRequest command,
		long revision,
		SyncContainer? pending,
		CancellationToken token)
	{
		SystemConfig downloaded = (await candidate.SystemConfigRepo.GetAll(token)).Single();
		if (downloaded.MasterDatasetKey != command.MasterDatasetKey || downloaded.CurrentRevision != revision)
		{
			throw new InvalidSyncBatchException("The selected dataset or revision does not match the download.");
		}
		LocalConfig local;
		if (pending is null)
		{
			local = new LocalConfig
			{
				Id = Guid.NewGuid(),
				LocalDatasetKey = command.LocalDatasetKey,
				DisplayName = command.LocalDatasetKey,
				LastLocalEdit = _shared.DateTimeService.UtcNow
			};
		}
		else
		{
			ILocalUnitOfWork localUnit = _factory.CreateLocal();
			local = (await localUnit.LocalConfigRepo.GetAll(token)).Single();
			SystemConfig current = (await localUnit.SystemConfigRepo.GetAll(token)).Single();
			if (downloaded.OwnerKey != current.OwnerKey || downloaded.MasterDatasetKey != current.MasterDatasetKey ||
				downloaded.BaseCurrencyId != current.BaseCurrencyId || downloaded.AmountPrecision != current.AmountPrecision ||
				downloaded.RatePrecision != current.RatePrecision || local.LocalDatasetKey != command.LocalDatasetKey)
			{
				throw new InvalidSyncBatchException("The downloaded settings do not match the Local database.");
			}
			if (pending.Batches.Count != 0)
			{
				LocalRegistration registration = await candidate.LocalRegistrationRepo.GetByLocalDatasetKey(command.LocalDatasetKey, token)
					?? throw new InvalidSyncBatchException("The snapshot has no registration for the submitted batches.");
				foreach (SyncBatch batch in pending.Batches)
				{
					LocalSyncBatch? receipt = await candidate.LocalSyncBatchRepo.GetBySyncKey(registration.Id, batch.SyncKey, token);
					if (receipt is null || receipt.Revision > revision)
					{
						throw new InvalidSyncBatchException("Downloaded snapshot does not confirm every submitted batch.");
					}
				}
			}
		}
		SyncContainer installed = new()
		{
			FormatVersion = SyncContainer.CurrentFormatVersion, SchemaVersion = pending?.SchemaVersion ?? 1,
			MasterDatasetKey = command.MasterDatasetKey, LocalDatasetKey = command.LocalDatasetKey, Revision = revision
		};
		await using IUnitOfWorkTransaction transaction = await candidate.BeginTransaction(token);
		try
		{
			await _prepareCandidate.Prepare(
				candidate,
				local,
				new LocalJson { Json = _shared.JsonService.Serialize(installed) },
				token);
			token.ThrowIfCancellationRequested();
			await candidate.CommitTransaction(transaction, CancellationToken.None);
		}
		catch
		{
			await candidate.RollbackTransaction(transaction, CancellationToken.None);
			throw;
		}
	}
}
