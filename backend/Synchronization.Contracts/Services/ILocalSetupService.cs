using Synchronization.Contracts.Services.LocalSetups;

namespace Synchronization.Contracts.Services;

/// <summary>
/// Manages installed Locals and cloud actions in the Databases panel.
/// </summary>
public interface ILocalSetupService
{
	/// <summary>
	/// Resolves the last usable selection. Null requests the picker. Access errors allow retry.
	/// </summary>
	public Task<LocalInfo?> GetCurrentLocal(
		CancellationToken cancellationToken = default);

	/// <summary>
	/// Lists usable Locals and reports unavailable files with their failure reasons.
	/// </summary>
	public Task<LocalDiscoveryInfo> GetLocals(
		CancellationToken cancellationToken = default);

	/// <summary>
	/// Selects the workspace and records its key after a successful open.
	/// </summary>
	public Task OpenLocal(
		string localDatasetKey,
		CancellationToken cancellationToken = default);

	/// <summary>
	/// Creates a standalone Local offline and returns its key for opening.
	/// </summary>
	public Task<string> CreateLocal(
		CreateLocalParam param,
		CancellationToken cancellationToken = default);

	/// <summary>
	/// Matches visible Masters against installed Locals for the selected account.
	/// </summary>
	public Task<IReadOnlyList<MasterInfo>> GetMasters(
		string ownerKey,
		CancellationToken cancellationToken = default);

	/// <summary>
	/// Publishes and installs the selected Local before confirming activation.
	/// </summary>
	public Task CreateMaster(
		string localDatasetKey,
		string ownerKey,
		IProgress<SetupStage>? progress = null,
		CancellationToken cancellationToken = default);

	/// <summary>
	/// Commits owner-scoped deletion so linked Locals can recognize it later.
	/// </summary>
	public Task DeleteMaster(
		string ownerKey,
		string masterDatasetKey,
		CancellationToken cancellationToken = default);

	/// <summary>
	/// Returns the matched or newly installed Local key for opening.
	/// </summary>
	public Task<string> ConnectLocal(
		string ownerKey,
		string masterDatasetKey,
		string localName,
		IProgress<SetupStage>? progress = null,
		CancellationToken cancellationToken = default);

	/// <summary>
	/// After confirmation, clears the link and preserves edits without waiting for the server.
	/// </summary>
	public Task DisconnectLocal(
		string localDatasetKey,
		CancellationToken cancellationToken = default);
}
