using Exchange.Models.Databases;

namespace Master.Contracts.Services;

/// <summary>
/// Manages publications and registrations under the authenticated owner.
/// </summary>
public interface IMasterAdministrationService
{
	/// <summary>
	/// Lists visible publications for the authenticated owner so the client can match installed Locals.
	/// </summary>
	public Task<IReadOnlyList<MasterPublicInfo>> ListMasters(
		CancellationToken cancellationToken = default);

	/// <summary>
	/// Publishes or resumes a backup and returns the server key for the initial download.
	/// </summary>
	public Task<string> CreateMaster(
		CreateMasterParam param,
		CancellationToken cancellationToken = default);

	/// <summary>
	/// Registers or recognizes the Local and returns the minimum revision for download.
	/// </summary>
	public Task<long> RegisterLocal(
		string masterDatasetKey,
		string localDatasetKey,
		CancellationToken cancellationToken = default);

	/// <summary>
	/// Removes the former registration on receipt of a disconnect notice.
	/// </summary>
	public Task UnregisterLocal(
		string masterDatasetKey,
		string localDatasetKey,
		CancellationToken cancellationToken = default);

	/// <summary>
	/// Commits owner-scoped deletion so linked Locals can recognize it later.
	/// </summary>
	public Task DeleteMaster(
		string masterDatasetKey,
		CancellationToken cancellationToken = default);
}
