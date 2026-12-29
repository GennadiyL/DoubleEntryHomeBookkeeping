using Exchange.Models.Databases;
using Business.Models.Enums;
using Business.Models.Constants;
using Business.Models.Entities.Config;
using Business.Models.Entities.Synchronizations;
using Business.Models.Exceptions;
using DataAccess.Contracts;
using DataAccess.Core.Entities;
using Exchange.Models.Synchronizations;
using Shared.Contracts;
using Synchronization.Contracts.Adapters;
using Synchronization.Contracts.Adapters.Databases;
using Synchronization.Contracts.Adapters.Master;
using Synchronization.Contracts.Services;
using Synchronization.Contracts.Services.Synchronizations;
using Synchronization.Impl.Operations.AcceptCapture;
using Synchronization.Impl.Operations.CaptureChanges;
using Synchronization.Impl.Operations.Download;
using Synchronization.Impl.Operations.LocalDataset;

namespace Synchronization.Impl.Services;

/// <summary>
/// Coordinates durable Local capture, submission, installation and acknowledgement.
/// Stores SyncContainer directly in LocalJson and restarts the workflow on each attempt.
/// Capture and tracking acceptance commit together before any remote submission.
/// Submission uncertainty retains original batch identities for safe replay.
/// Snapshot installation atomically prunes receipted batches and updates the installed revision.
/// Expected provider stops and caller cancellation return application outcomes.
/// Invalid data and Local persistence failures propagate without discarding pending work.
/// The host blocks business editing and supplies a fresh scope for each attempt.
/// Authorization remains the selected Master adapter's responsibility.
/// </summary>
internal sealed class SynchronizationService : ISynchronizationService
{
	private readonly SynchronizationGate _synchronizationGate;
	private readonly ISharedContext _sharedContext;
	private readonly IUnitOfWorkFactory _unitOfWorkFactory;
	private readonly IMasterAdapter? _masterAdapter;
	private readonly ILocalDatasetOperation _localDataset;
	private readonly IObsoleteMasterAdapter? _obsoleteMasterAdapter;
	private readonly ICaptureChangesOperation _captureChangesOperation;
	private readonly IAcceptCaptureOperation _acceptCaptureOperation;
	private readonly IDownloadOperation _downloadOperation;

	public SynchronizationService(
		ISharedContext sharedContext,
		IUnitOfWorkFactory unitOfWorkFactory,
		ICaptureChangesOperation captureChangesOperation,
		IAcceptCaptureOperation acceptCaptureOperation,
		IDownloadOperation downloadOperation,
		SynchronizationGate synchronizationGate,
		ILocalDatasetOperation localDataset,
		IObsoleteMasterAdapter? obsoleteMasterAdapter = null,
		IMasterAdapter? masterAdapter = null)
	{
		_synchronizationGate = synchronizationGate;
		_masterAdapter = masterAdapter;
		_localDataset = localDataset;
		_sharedContext = sharedContext;
		_unitOfWorkFactory = unitOfWorkFactory;
		_obsoleteMasterAdapter = obsoleteMasterAdapter;
		_captureChangesOperation = captureChangesOperation;
		_acceptCaptureOperation = acceptCaptureOperation;
		_downloadOperation = downloadOperation;
	}

	public Task<SynchronizeInfo> Synchronize(CancellationToken cancellationToken = default) => Synchronize(null, cancellationToken);

	public async Task<SynchronizeInfo> Synchronize(IProgress<SynchronizationStage>? progress, CancellationToken cancellationToken = default)
	{
		IDisposable operation;
		try
		{
			operation = await _synchronizationGate.Enter(cancellationToken);
		}
		catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
		{
			return Result(
				null,
				SynchronizationOutcome.Cancelled,
				null,
				SynchronizationCheckpoint.None);
		}

		using (operation)
		{
			try
			{
				return await Run(
					_unitOfWorkFactory.CreateLocal(),
					progress,
					cancellationToken);
			}
			finally
			{
				await _unitOfWorkFactory.CloseLocal();
			}
		}
	}

	private async Task<SynchronizeInfo> Run(
		ILocalUnitOfWork unitOfWork,
		IProgress<SynchronizationStage>? progress,
		CancellationToken cancellationToken)
	{
		LocalJson? row = await unitOfWork.LocalJsonRepo.GetById(EntitiesIds.LocalJsonId, CancellationToken.None);
		SyncContainer? container = ReadSyncContainer(row);
		SynchronizationCheckpoint checkpoint = SynchronizationCheckpoint.None;
		string? linkedLocalKey = null;
		try
		{
			cancellationToken.ThrowIfCancellationRequested();
			SystemConfig system = (await unitOfWork.SystemConfigRepo.GetAll(cancellationToken)).Single();
			LocalConfig local = (await unitOfWork.LocalConfigRepo.GetAll(cancellationToken)).Single();
			if (string.IsNullOrWhiteSpace(system.MasterDatasetKey) || string.IsNullOrWhiteSpace(local.LocalDatasetKey))
			{
				throw new InvalidSyncBatchException("Synchronization requires both dataset identities.");
			}
			if (container is not null &&
			    (container.MasterDatasetKey != system.MasterDatasetKey ||
				container.LocalDatasetKey != local.LocalDatasetKey ||
				container.Revision != system.CurrentRevision))
			{
				throw new InvalidSyncBatchException("Saved container does not match the Local dataset and installed revision.");
			}

			linkedLocalKey = system.OwnerKey is null ? null : local.LocalDatasetKey;
			progress?.Report(SynchronizationStage.CheckingAccess);
			AuthorizationResult authorization =
				system.OwnerKey is not null
					? await (_masterAdapter ?? throw new InvalidOperationException("Missing database adapter.")).CheckAuthorization(
						system.OwnerKey, system.MasterDatasetKey, local.LocalDatasetKey, cancellationToken)
					: await _obsoleteMasterAdapter!.CheckAuthorization(
					system.MasterDatasetKey,
					local.LocalDatasetKey,
					cancellationToken);
			if (authorization == AuthorizationResult.LoginRequired)
			{
				return Result(
					container,
					SynchronizationOutcome.AuthorizationRequired,
					null,
					checkpoint);
			}

			progress?.Report(SynchronizationStage.CapturingChanges);
			container = await Capture(
				unitOfWork,
				container,
				system.MasterDatasetKey,
				system.CurrentRevision,
				local,
				cancellationToken);
			checkpoint = SynchronizationCheckpoint.Captured;
			cancellationToken.ThrowIfCancellationRequested();

			progress?.Report(SynchronizationStage.SynchronizingWithMaster);
			SynchronizeResponse merged =
				system.OwnerKey is not null
					? await _masterAdapter!.Synchronize(system.OwnerKey, new SynchronizeRequest { Container = container }, cancellationToken)
					: await _obsoleteMasterAdapter!.Synchronize(new SynchronizeRequest { Container = container }, cancellationToken);
			if (merged.Revision < container.Revision || merged.Revision < system.CurrentRevision)
			{
				throw new InvalidSyncBatchException("Master returned a revision older than the installed database.");
			}
			checkpoint = SynchronizationCheckpoint.Submitted;

			if (container.Batches.Count != 0 || merged.Revision != container.Revision)
			{
				if (HasChanges(await _captureChangesOperation.Run(cancellationToken)))
				{
					throw new InvalidSyncBatchException("Uncaptured Local changes prevent snapshot installation.");
				}
				long installed = await _downloadOperation.Run(new DownloadRequest
				{
					MasterDatasetKey = container.MasterDatasetKey,
					LocalDatasetKey = container.LocalDatasetKey,
					MinimumRevision = merged.Revision
				}, container, progress, cancellationToken);
				container = container with { Revision = installed };
			}
			checkpoint = SynchronizationCheckpoint.Installed;
			cancellationToken.ThrowIfCancellationRequested();

			progress?.Report(SynchronizationStage.Acknowledging);
			AcknowledgeRequest acknowledgement = new()
			{
				MasterDatasetKey = container.MasterDatasetKey,
				LocalDatasetKey = container.LocalDatasetKey,
				InstalledRevision = container.Revision
			};
			AcknowledgeResponse result = system.OwnerKey is not null
				? await _masterAdapter!.Acknowledge(system.OwnerKey, acknowledgement, cancellationToken)
				: await _obsoleteMasterAdapter!.Acknowledge(acknowledgement, cancellationToken);
			if (!result.IsSuccess)
			{
				return Result(
					container,
					SynchronizationOutcome.Deferred,
					SynchronizationStopReason.AcknowledgementNotAccepted,
					checkpoint);
			}
			return Result(container, SynchronizationOutcome.Complete, null, SynchronizationCheckpoint.None);
		}
		catch (MasterOperationException error) when (
			linkedLocalKey is not null &&
			error.Failure is MasterFailure.MasterDeleted or MasterFailure.RegistrationRemoved)
		{
			await _unitOfWorkFactory.CloseLocal();
			await _localDataset.Detach(linkedLocalKey, CancellationToken.None);
			SynchronizationStopReason reason = error.Failure == MasterFailure.MasterDeleted
				? SynchronizationStopReason.MasterDeleted
				: SynchronizationStopReason.RegistrationRemoved;
			return Result(
				null,
				SynchronizationOutcome.Disconnected,
				reason,
				checkpoint);
		}
		catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
		{
			return Result(
				container,
				SynchronizationOutcome.Cancelled,
				null,
				checkpoint);
		}
		catch (MasterBusyException)
		{
			return Result(
				container,
				SynchronizationOutcome.Deferred,
				SynchronizationStopReason.MasterBusy,
				checkpoint);
		}
		catch (MasterRequestException exception)
		{
			SynchronizationOutcome outcome = exception.Reason is SynchronizationStopReason.TokenMissing or
				SynchronizationStopReason.TokenExpired or SynchronizationStopReason.TokenRejected
				? SynchronizationOutcome.AuthorizationRequired : SynchronizationOutcome.Deferred;
			return Result(container, outcome, exception.Reason, checkpoint);
		}
	}

	private SyncContainer? ReadSyncContainer(LocalJson? row)
	{
		if (row is null || row.Json.Length == 0)
		{
			return null;
		}
		SyncContainer container =
			_sharedContext.JsonService.Deserialize<SyncContainer>(row.Json)
			?? throw new InvalidSyncBatchException("Synchronization JSON is empty.");
		if (container.FormatVersion != SyncContainer.CurrentFormatVersion ||
		    container.SchemaVersion != 1 ||
		    container.Revision < 0 ||
			string.IsNullOrWhiteSpace(container.MasterDatasetKey) ||
		    string.IsNullOrWhiteSpace(container.LocalDatasetKey))
		{
			throw new InvalidSyncBatchException("Saved synchronization container is invalid or unsupported.");
		}
		return container;
	}

	private async Task<SyncContainer> Capture(
		ILocalUnitOfWork unitOfWork,
		SyncContainer? previous,
		string masterDatasetKey,
		long installedRevision,
		LocalConfig local,
		CancellationToken cancellationToken)
	{
		await using IUnitOfWorkTransaction transaction = await unitOfWork.BeginTransaction(cancellationToken);
		try
		{
			SyncBatch batch = await _captureChangesOperation.Run(cancellationToken);
			SyncContainer container = new()
			{
				FormatVersion = SyncContainer.CurrentFormatVersion,
				SchemaVersion = 1,
				Revision = installedRevision,
				MasterDatasetKey = masterDatasetKey,
				LocalDatasetKey = local.LocalDatasetKey
			};

			if (previous is not null)
			{
				container.Batches.AddRange(previous.Batches);
			}

			if (HasChanges(batch))
			{
				container.Batches.Add(batch);
			}

			LocalJson? row = await unitOfWork.LocalJsonRepo.GetById(EntitiesIds.LocalJsonId, cancellationToken);
			string json = _sharedContext.JsonService.Serialize(container);
			if (row is null)
			{
				unitOfWork.LocalJsonRepo.Add(new LocalJson { Json = json });
			}
			else
			{
				row.Json = json;
				unitOfWork.LocalJsonRepo.Update(row);
			}

			await unitOfWork.SaveChanges(cancellationToken);
			await _acceptCaptureOperation.Run(cancellationToken);
			await unitOfWork.CommitTransaction(transaction, CancellationToken.None);
			return container;
		}
		catch
		{
			await unitOfWork.RollbackTransaction(transaction, CancellationToken.None);
			throw;
		}
	}

	private static bool HasChanges(SyncBatch batch) => batch.Added.Count + batch.Updated.Count + batch.Deleted.Count != 0;

	private static SynchronizeInfo Result(
		SyncContainer? container,
		SynchronizationOutcome outcome,
		SynchronizationStopReason? reason,
		SynchronizationCheckpoint checkpoint) => new()
	{
		Outcome = outcome,
		Reason = reason,
		Checkpoint = checkpoint,
		Revision = container?.Revision
	};
}
