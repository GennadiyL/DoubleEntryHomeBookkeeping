using Synchronization.Contracts.Services.Setups;
using Exchange.Models.Synchronizations;
using Synchronization.Contracts.Adapters.Master;
using Synchronization.Contracts.Services.Synchronizations;

namespace Synchronization.Impl.Operations.Download;

/// <summary>
/// Defines the internal download and installation stage of synchronization.
/// Install receives the minimum snapshot revision and dataset identities.
/// The implementation must download into a candidate database before activation.
/// Schema checks, Local settings preservation and cumulative rebuild precede activation.
/// Returns the actual installed version only after successful activation.
/// Partial downloads and installation failures must preserve durable recovery state.
/// It must not acknowledge a download before the database becomes usable.
/// The operation remains internal to the Synchronization workflow.
/// </summary>
internal interface IDownloadOperation
{
	[Obsolete("Use ILocalSetupService.CreateLocal or ConnectLocal in the Databases namespace.")]
	public Task<long> RunInitial(
		DownloadRequest command,
		Func<CancellationToken, Task<StartupState>> check,
		IProgress<SetupStage>? progress,
		CancellationToken cancellationToken);

	public Task<long> Run(DownloadRequest command, SyncContainer pending, IProgress<SynchronizationStage>? progress, CancellationToken cancellationToken = default);
}
