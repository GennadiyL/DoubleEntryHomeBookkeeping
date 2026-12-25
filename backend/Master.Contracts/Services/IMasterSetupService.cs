using Exchange.Models.Setups;

namespace Master.Contracts.Services;

/// <summary>
/// Provides the Master operations used before initial Local installation.
/// Discovery lists identities without opening each database.
/// Creation initializes a new Master from the deployment template.
/// Registration is independent of creation and also supports existing Masters.
/// Each write holds exclusive access to the selected Master.
/// Registration alone never publishes a new snapshot revision.
/// IMasterService handles Download and Acknowledge after registration.
/// </summary>
[Obsolete("Use Master.Contracts.Services.IMasterAdministrationService.")]
public interface IMasterSetupService
{
	/// <summary>
	/// Lists published Master identities in ascending order for the Setup selector.
	/// An empty list means no matching objects. Storage access failures propagate.
	/// </summary>
	public Task<IReadOnlyList<MasterInfo>> GetMasters(CancellationToken cancellationToken = default);

	/// <summary>
	/// Publishes a complete Master without overwriting an existing dataset.
	/// A repeat with identical settings succeeds without registering a Local.
	/// </summary>
	public Task CreateMaster(CreateMasterParam param, CancellationToken cancellationToken = default);

	/// <summary>
	/// Checks the selected Master schema and registers the Local once for that Master.
	/// Returns the current revision as the minimum for Download without advancing it.
	/// </summary>
	public Task<long> RegisterLocal(string masterId, string localDatasetKey, CancellationToken cancellationToken = default);
}
