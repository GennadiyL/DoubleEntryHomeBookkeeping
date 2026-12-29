using Business.Models.Constants;
using System.Text.Json;
using Business.Models.Entities.Config;
using Business.Models.Entities.Synchronizations;
using Business.Models.Enums;
using Business.Models.Exceptions;
using DataAccess.Contracts;
using DataAccess.Contracts.Commands;
using DataAccess.Core.Entities;
using Exchange.Models.Synchronizations;
using Shared.Contracts.Storage;
using Master.Contracts.Services;
using Master.Contracts.Services.Synchronizations;
using Master.Impl.Operations.ApplySyncBatch;
using Master.Impl.Utils;
using Shared.Contracts;
using Master.Impl.Operations.MasterRegistry;
using Master.Impl.Operations.MasterStorage;

namespace Master.Impl.Services;

/// <summary>
/// Coordinates ordered Local submissions against the scoped Master database.
/// Infrastructure authorizes identities before entering this business service.
/// Validates exchange versions, dataset identity and Local registration.
/// Serializes authenticated calls per Owner and links loss of ownership to cancellation.
/// Downloads into a temporary working folder and publishes each new committed revision.
/// Each batch uses its own serializable database transaction, acquired before reads.
/// The database transaction serializes receipt checks and revision allocation.
/// Business changes, their receipt and the Master revision commit together.
/// Retries skip matching receipts and reject changed content under the same key.
/// Merge failure rolls back the active transaction; publication failure stops further batches.
/// A failed publication requires a new API scope and fresh working copy for retry.
/// All operations use factory units and close connections before temporary directory cleanup.
/// </summary>
internal sealed class MasterService : IMasterService
{
	private static JsonSerializerOptions JsonOptions => new() { ReferenceHandler = null };
	private readonly ISharedContext _sharedContext;
	private readonly IUnitOfWorkFactory _unitOfWorkFactory;
	private readonly ICreateSnapshotCommand _createSnapshotCommand;
	private readonly IApplySyncBatchOperation _applySyncBatchOperation;
	private readonly IMasterStorageOperation _masterStorageOperation;
	private readonly IMasterRegistryOperation? _registry;
	private readonly IStorageLockFactory _storageLockFactory;

	public MasterService(
		ISharedContext sharedContext,
		IUnitOfWorkFactory unitOfWorkFactory,
		ICreateSnapshotCommand createSnapshotCommand,
		IApplySyncBatchOperation applySyncBatchOperation,
		IMasterStorageOperation masterStorageOperation,
		IStorageLockFactory storageLockFactory,
		IMasterRegistryOperation? registry = null)
	{
		_sharedContext = sharedContext;
		_unitOfWorkFactory = unitOfWorkFactory;
		_createSnapshotCommand = createSnapshotCommand;
		_applySyncBatchOperation = applySyncBatchOperation;
		_masterStorageOperation = masterStorageOperation;
		_storageLockFactory = storageLockFactory;
		_registry = registry;
	}

	public async Task<SynchronizeResponse> Synchronize(SynchronizeRequest request, CancellationToken cancellationToken = default)
	{
		ValidateRequest(request, cancellationToken);
		SyncContainer container = CopyContainer(request.Container);
		await using MasterAccess access = await AcquireAccess(container.MasterDatasetKey, cancellationToken);
		string directory = Path.Combine(
			_sharedContext.ConfigurationService.GetTempDirectory(), MasterStorageNames.Directory(container.MasterDatasetKey));
		try
		{
			Business.Models.Entities.Administration.Master? publication = _registry is null ? null :
				await _registry.Require(
					container.MasterDatasetKey,
					container.LocalDatasetKey,
					access);
			await _masterStorageOperation.DownloadMaster(
				container.MasterDatasetKey,
				Path.Combine(directory, StorageValues.MasterFileName),
				access.MasterLock,
				access.Token);
			IMasterUnitOfWork unitOfWork = _unitOfWorkFactory.CreateMaster(container.MasterDatasetKey);
			if (publication?.State == MasterState.Active)
			{
				await CheckRegistration(
					unitOfWork,
					container.LocalDatasetKey,
					access);
			}
			long revision = await ProcessBatches(
				unitOfWork,
				container,
				access);
			access.Token.ThrowIfCancellationRequested();
			if (_registry is not null)
			{
				await _registry.Contact(
					publication!,
					true,
					access.Token);
				await _registry.Reclaim(
					container.MasterDatasetKey,
					access,
					revision);
			}
			return new SynchronizeResponse { Revision = revision };
		}
		finally
		{
			await _unitOfWorkFactory.CloseMaster(container.MasterDatasetKey);
			_masterStorageOperation.Close(directory);
		}
	}

	private async Task CheckRegistration(
		IMasterUnitOfWork unit,
		string local,
		MasterAccess access)
	{
		string key = unit.MasterDatasetKey;
		SystemConfig config = await GetConfiguration(
			unit,
			key,
			access);
		(bool registered, bool changed) = await _registry!.Cleanup(
			unit,
			local,
			access.Token);
		if (changed)
		{
			await UploadMetadata(
				key,
				config.CurrentRevision,
				access);
		}
		if (!registered)
		{
			await _registry.Reclaim(
				key,
				access,
				config.CurrentRevision);
			throw MasterKeyHelper.Removed();
		}
	}

	private async Task UploadMetadata(
		string key,
		long revision,
		MasterAccess access)
	{
		await _createSnapshotCommand.CreateSnapshot(key, access.Token);
		string directory = Path.Combine(_sharedContext.ConfigurationService.GetTempDirectory(), MasterStorageNames.Directory(key));
		await _masterStorageOperation.UploadMaster(
			key,
			Path.Combine(directory, MasterStorageNames.SnapshotFile(revision)),
			access.MasterLock,
			access.Token);
	}

	private async Task<MasterAccess> AcquireAccess(string? legacyLockKey, CancellationToken token)
	{
		if (_registry is not null)
		{
			return await _registry.AcquireOwner(token);
		}
		IStorageLock? lease = null;
		if (legacyLockKey is not null)
		{
			lease = await _storageLockFactory.TryAcquire(MasterStorageNames.MasterRelativePath(legacyLockKey), token)
				?? throw new MasterBusyException();
		}
		return new MasterAccess(
			lease,
			null,
			token);
	}

	private static void ValidateRequest(SynchronizeRequest request, CancellationToken cancellationToken)
	{
		ArgumentNullException.ThrowIfNull(request);
		ArgumentNullException.ThrowIfNull(request.Container);
		cancellationToken.ThrowIfCancellationRequested();
		SyncContainer container = request.Container;
		if (container.FormatVersion != SyncContainer.CurrentFormatVersion ||
			container.SchemaVersion != 1 ||
			string.IsNullOrWhiteSpace(container.MasterDatasetKey) ||
			string.IsNullOrWhiteSpace(container.LocalDatasetKey))
		{
			throw new InvalidSyncBatchException($"Synchronization requires format version {SyncContainer.CurrentFormatVersion}, schema version 1 and both dataset identities.");
		}
	}

	private SyncContainer CopyContainer(SyncContainer container)
	{
		try
		{
			return _sharedContext.JsonService.Deserialize<SyncContainer>(
				_sharedContext.JsonService.Serialize(container, JsonOptions), JsonOptions)!;
		}
		catch (JsonException exception)
		{
			throw new InvalidSyncBatchException($"Invalid synchronization document: {exception.Message}", exception);
		}
	}

	private async Task<long> ProcessBatches(
		IMasterUnitOfWork unitOfWork,
		SyncContainer container,
		MasterAccess access)
	{
		long revision = 0;
		for (int index = 0; index < Math.Max(1, container.Batches.Count); index++)
		{
			(long currentRevision, bool applied) = await ProcessBatchTransaction(
				unitOfWork,
				container,
				index,
				access);
			revision = currentRevision;
			if (applied)
			{
				await UploadRevision(
					unitOfWork.MasterDatasetKey,
					revision,
					access);
			}
		}
		return revision;
	}

	private async Task<(long Revision, bool Applied)> ProcessBatchTransaction(
		IMasterUnitOfWork unitOfWork,
		SyncContainer container,
		int index,
		MasterAccess access)
	{
		access.Token.ThrowIfCancellationRequested();
		await using IUnitOfWorkTransaction transaction = await unitOfWork.BeginTransaction(access.Token);
		try
		{
			(long revision, bool applied) = await ProcessSubmission(
				unitOfWork,
				container,
				index,
				access);
			await CommitBatch(
				unitOfWork,
				transaction,
				access.Token);
			return (revision, applied);
		}
		catch
		{
			await RollbackBatch(unitOfWork, transaction);
			throw;
		}
	}

	private async Task<(long Revision, bool Applied)> ProcessSubmission(
		IMasterUnitOfWork unitOfWork,
		SyncContainer container,
		int index,
		MasterAccess access)
	{
		SystemConfig config = await GetConfiguration(
			unitOfWork,
			container.MasterDatasetKey,
			access);
		LocalRegistration local = await GetRegistration(
			unitOfWork,
			container.LocalDatasetKey,
			access.Token);
		long previousRevision = config.CurrentRevision;
		if (container.Batches.Count != 0)
		{
			await ApplyBatch(
				unitOfWork,
				container.Batches[index],
				config,
				local,
				access.Token);
		}
		return (config.CurrentRevision, config.CurrentRevision != previousRevision);
	}

	private async Task UploadRevision(
		string masterDatasetKey,
		long revision,
		MasterAccess access)
	{
		access.Token.ThrowIfCancellationRequested();
		await _createSnapshotCommand.CreateSnapshot(masterDatasetKey, access.Token);
		string directory = Path.Combine(
			_sharedContext.ConfigurationService.GetTempDirectory(), MasterStorageNames.Directory(masterDatasetKey));
		string sourceFilePath = Path.Combine(directory, MasterStorageNames.SnapshotFile(revision));
		await _masterStorageOperation.UploadSnapshot(
			masterDatasetKey,
			revision,
			sourceFilePath,
			access.Token);
		access.Token.ThrowIfCancellationRequested();
		await _masterStorageOperation.UploadMaster(
			masterDatasetKey,
			sourceFilePath,
			access.MasterLock,
			access.Token);
	}

	private async Task ApplyBatch(
		IMasterUnitOfWork unitOfWork,
		SyncBatch batch,
		SystemConfig config,
		LocalRegistration local,
		CancellationToken cancellationToken)
	{
		string hash = GetBatchHash(batch);
		LocalSyncBatch? receipt = await unitOfWork.LocalSyncBatchRepo.GetBySyncKey(local.Id, batch.SyncKey, cancellationToken);
		if (receipt is not null)
		{
			ValidateReceipt(receipt, hash);
		}
		else
		{
			await ApplyNewBatch(
				unitOfWork,
				batch,
				config,
				local,
				hash,
				cancellationToken);
		}
	}

	private string GetBatchHash(SyncBatch batch)
	{
		if (batch is null || string.IsNullOrWhiteSpace(batch.SyncKey))
		{
			throw new InvalidSyncBatchException("Every batch requires its immutable SyncKey.");
		}
		return SyncBatchHash.Calculate(_sharedContext.JsonService.Serialize(batch, JsonOptions));
	}

	private static void ValidateReceipt(LocalSyncBatch receipt, string hash)
	{
		if (receipt.PayloadHash != hash)
		{
			throw new InvalidSyncBatchException($"Batch {receipt.SyncKey} was already applied with different content.");
		}
	}

	private async Task ApplyNewBatch(
		IMasterUnitOfWork unitOfWork,
		SyncBatch batch,
		SystemConfig config,
		LocalRegistration local,
		string hash,
		CancellationToken cancellationToken)
	{
		long revision = AllocateRevision(config);
		await _applySyncBatchOperation.Run(
			unitOfWork.MasterDatasetKey,
			batch,
			local.Id,
			revision,
			cancellationToken);
		RecordAppliedBatch(
			unitOfWork,
			batch,
			config,
			local,
			hash,
			revision);
		await unitOfWork.SaveChanges(cancellationToken);
	}

	private static long AllocateRevision(SystemConfig config)
	{
		if (config.CurrentRevision == long.MaxValue)
		{
			throw new InvalidSyncBatchException("The Master revision is exhausted.");
		}
		return config.CurrentRevision + 1;
	}

	private void RecordAppliedBatch(
		IMasterUnitOfWork unitOfWork,
		SyncBatch batch,
		SystemConfig config,
		LocalRegistration local,
		string hash,
		long revision)
	{
		unitOfWork.LocalSyncBatchRepo.Add(new LocalSyncBatch
		{
			Id = Guid.NewGuid(),
			LocalRegistrationId = local.Id,
			SyncKey = batch.SyncKey,
			Revision = revision,
			PayloadHash = hash
		});
		config.CurrentRevision = revision;
		unitOfWork.SystemConfigRepo.Update(config);
	}

	private async Task CommitBatch(
		IMasterUnitOfWork unitOfWork,
		IUnitOfWorkTransaction transaction,
		CancellationToken cancellationToken)
	{
		cancellationToken.ThrowIfCancellationRequested();
		await unitOfWork.CommitTransaction(transaction, cancellationToken);
	}

	private async Task RollbackBatch(
		IMasterUnitOfWork unitOfWork,
		IUnitOfWorkTransaction transaction)
	{
		try
		{
			await unitOfWork.RollbackTransaction(transaction, CancellationToken.None);
		}
		catch (Exception exception)
		{
			_sharedContext.LogService.Error("Master synchronization rollback failed.", exception);
		}
	}

	private async Task<SystemConfig> GetConfiguration(
		IMasterUnitOfWork unitOfWork,
		string masterDatasetKey,
		MasterAccess access)
	{
		ICollection<SystemConfig> configurations = await unitOfWork.SystemConfigRepo.GetAll(access.Token);
		if (configurations.Count != 1 ||
			configurations.Single().CurrentRevision < 0 ||
			configurations.Single().MasterDatasetKey != masterDatasetKey)
		{
			throw new InvalidSyncBatchException("The request does not identify the configured Master dataset.");
		}
		if (configurations.Single().OwnerKey != access.OwnerKey)
		{
			throw MasterKeyHelper.Unavailable();
		}
		return configurations.Single();
	}

	private async Task<LocalRegistration> GetRegistration(
		IMasterUnitOfWork unitOfWork,
		string localDatasetKey,
		CancellationToken cancellationToken)
	{
		LocalRegistration? local = await unitOfWork.LocalRegistrationRepo.GetByLocalDatasetKey(localDatasetKey, cancellationToken);
		if (local is null)
		{
			if (_registry is not null)
			{
				throw MasterKeyHelper.Removed();
			}
			throw new InvalidSyncBatchException("The submitting Local is not registered on this Master.");
		}
		return local;
	}

	public async Task<DownloadResponse> Download(DownloadRequest request, CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(request);
		cancellationToken.ThrowIfCancellationRequested();
		DownloadRequest download = request with { };
		if (string.IsNullOrWhiteSpace(download.MasterDatasetKey) ||
			string.IsNullOrWhiteSpace(download.LocalDatasetKey) ||
			download.MinimumRevision < 0)
		{
			throw new InvalidSyncBatchException("Download requires both dataset identities and a nonnegative minimum revision.");
		}
		await using MasterAccess access = await AcquireAccess(null, cancellationToken);
		Business.Models.Entities.Administration.Master? publication = _registry is null ? null :
			await _registry.Require(
				download.MasterDatasetKey,
				download.LocalDatasetKey,
				access);
		string directory = Path.Combine(_sharedContext.ConfigurationService.GetTempDirectory(), StorageValues.DownloadDirectoryName(Guid.NewGuid()));
		MemoryStream content = new();
		try
		{
			await _masterStorageOperation.DownloadMaster(
				download.MasterDatasetKey,
				Path.Combine(directory, StorageValues.MasterFileName),
				access.MasterLock,
				access.Token);
			long revision;
			try
			{
				IMasterUnitOfWork unitOfWork = _unitOfWorkFactory.CreateMaster(download.MasterDatasetKey, directory);
				SystemConfig config = await GetConfiguration(
					unitOfWork,
					download.MasterDatasetKey,
					access);
				await GetRegistration(
					unitOfWork,
					download.LocalDatasetKey,
					access.Token);
				revision = config.CurrentRevision;
				if (revision < download.MinimumRevision)
				{
					throw new InvalidSyncBatchException("The Master revision is below the requested minimum revision.");
				}
			}
			finally
			{
				await _unitOfWorkFactory.CloseMaster(download.MasterDatasetKey, directory);
			}
			string path = Path.Combine(directory, StorageValues.MasterFileName);
			if (revision != 0)
			{
				path = Path.Combine(directory, MasterStorageNames.SnapshotFile(revision));
				await _masterStorageOperation.DownloadSnapshot(
					download.MasterDatasetKey,
					revision,
					path,
					access.Token);
			}
			await using (FileStream source = _sharedContext.FileService.Open(path, new FileStreamOptions
			{
				Mode = FileMode.Open,
				Access = FileAccess.Read,
				Share = FileShare.Read,
				Options = FileOptions.Asynchronous | FileOptions.SequentialScan
			}))
			{
				await source.CopyToAsync(content, access.Token);
			}
			access.Token.ThrowIfCancellationRequested();
			if (_registry is not null)
			{
				await _registry.Contact(
					publication!,
					false,
					access.Token);
			}
			content.Position = 0;
			return new DownloadResponse { Revision = revision, Content = content };
		}
		catch
		{
			await content.DisposeAsync();
			throw;
		}
		finally
		{
			_masterStorageOperation.Close(directory);
		}
	}

	public async Task<AcknowledgeResponse> Acknowledge(AcknowledgeRequest request, CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(request);
		cancellationToken.ThrowIfCancellationRequested();
		AcknowledgeRequest acknowledgement = request with { };
		if (string.IsNullOrWhiteSpace(acknowledgement.MasterDatasetKey) ||
			string.IsNullOrWhiteSpace(acknowledgement.LocalDatasetKey) ||
			acknowledgement.InstalledRevision < 0)
		{
			throw new InvalidSyncBatchException("Acknowledgement requires both dataset identities and a nonnegative installed revision.");
		}
		await using MasterAccess access = await AcquireAccess(acknowledgement.MasterDatasetKey, cancellationToken);
		string directory = Path.Combine(
			_sharedContext.ConfigurationService.GetTempDirectory(), MasterStorageNames.Directory(acknowledgement.MasterDatasetKey));
		try
		{
			Business.Models.Entities.Administration.Master? publication = _registry is null ? null :
				await _registry.Require(
					acknowledgement.MasterDatasetKey,
					acknowledgement.LocalDatasetKey,
					access);
			await _masterStorageOperation.DownloadMaster(
				acknowledgement.MasterDatasetKey,
				Path.Combine(directory, StorageValues.MasterFileName),
				access.MasterLock,
				access.Token);
			IMasterUnitOfWork unitOfWork = _unitOfWorkFactory.CreateMaster(acknowledgement.MasterDatasetKey);
			if (publication?.State == MasterState.Active)
			{
				await CheckRegistration(
					unitOfWork,
					acknowledgement.LocalDatasetKey,
					access);
			}
			if (await AcknowledgeTransaction(
				unitOfWork,
				acknowledgement,
				access))
			{
				if (_registry is not null)
				{
					await _registry.Cleanup(
						unitOfWork,
						null,
						access.Token);
				}
				SystemConfig config = await GetConfiguration(
					unitOfWork,
					acknowledgement.MasterDatasetKey,
					access);
				await UploadMetadata(
					acknowledgement.MasterDatasetKey,
					config.CurrentRevision,
					access);
			}
			access.Token.ThrowIfCancellationRequested();
			if (_registry is not null)
			{
				await _registry.Contact(
					publication!,
					true,
					access.Token);
			}
			return new AcknowledgeResponse { IsSuccess = true };
		}
		finally
		{
			await _unitOfWorkFactory.CloseMaster(acknowledgement.MasterDatasetKey);
			_masterStorageOperation.Close(directory);
		}
	}

	private async Task<bool> AcknowledgeTransaction(
		IMasterUnitOfWork unitOfWork,
		AcknowledgeRequest request,
		MasterAccess access)
	{
		access.Token.ThrowIfCancellationRequested();
		await using IUnitOfWorkTransaction transaction = await unitOfWork.BeginTransaction(access.Token);
		try
		{
			bool changed = await RecordAcknowledgement(
				unitOfWork,
				request,
				access);
			await CommitBatch(
				unitOfWork,
				transaction,
				access.Token);
			return changed;
		}
		catch
		{
			await RollbackBatch(unitOfWork, transaction);
			throw;
		}
	}

	private async Task<bool> RecordAcknowledgement(
		IMasterUnitOfWork unitOfWork,
		AcknowledgeRequest request,
		MasterAccess access)
	{
		SystemConfig config = await GetConfiguration(
			unitOfWork,
			request.MasterDatasetKey,
			access);
		LocalRegistration local = await GetRegistration(
			unitOfWork,
			request.LocalDatasetKey,
			access.Token);
		if (request.InstalledRevision > config.CurrentRevision)
		{
			throw new InvalidSyncBatchException("The installed revision exceeds the current Master revision.");
		}
		if (request.InstalledRevision < local.SyncRevision ||
			(_registry is null && request.InstalledRevision == local.SyncRevision && local.SyncDateTime is not null))
		{
			return false;
		}
		local.SyncRevision = request.InstalledRevision;
		local.SyncDateTime = _sharedContext.DateTimeService.UtcNow;
		unitOfWork.LocalRegistrationRepo.Update(local);
		await unitOfWork.SaveChanges(access.Token);
		return true;
	}

}
