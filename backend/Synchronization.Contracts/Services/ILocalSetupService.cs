using Exchange.Models.Setups;
using Synchronization.Contracts.Services.Setups;

namespace Synchronization.Contracts.Services;

/// <summary>
/// Coordinates startup and initial installation for one client installation.
/// Create and Connect recheck that the Local database is missing or critically corrupted.
/// Both flows register the session key, download, prepare, install and acknowledge.
/// The caller supplies one Local key throughout the Setup session.
/// Progress is optional and cancellation ends when installation begins.
/// After a failed call the UI checks startup state again before choosing recovery.
/// An installed Local database survives acknowledgement failure.
/// </summary>
[Obsolete("Use Synchronization.Contracts.Services.Databases.ILocalSetupService.")]
public interface ILocalSetupService
{
	/// <summary>
	/// Checks Local presence, schema and configuration for startup routing.
	/// Access errors and incompatible schemas propagate without enabling replacement.
	/// </summary>
	public Task<StartupState> GetStartupState(CancellationToken cancellationToken = default);

	/// <summary>
	/// Returns the available Master identities in ascending order for manual selection.
	/// </summary>
	public Task<IReadOnlyList<MasterInfo>> GetMasters(CancellationToken cancellationToken = default);

	/// <summary>
	/// Creates a new Master and installs its first Local without reporting progress.
	/// </summary>
	public Task Create(CreateLocalParam param, CancellationToken cancellationToken = default);

	/// <summary>
	/// Creates a Master and installs its first Local while reporting the active stage to the UI.
	/// </summary>
	public Task Create(CreateLocalParam param, IProgress<SetupStage> progress, CancellationToken cancellationToken = default);

	/// <summary>
	/// Registers and installs a Local for the selected Master without reporting progress.
	/// </summary>
	public Task Connect(string masterId, string localDatasetKey, CancellationToken cancellationToken = default);

	/// <summary>
	/// Registers and installs a Local for the selected Master while reporting the active stage to the UI.
	/// </summary>
	public Task Connect(
		string masterId,
		string localDatasetKey,
		IProgress<SetupStage> progress,
		CancellationToken cancellationToken = default);
}
