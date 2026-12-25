using Business.Models.Enums;
using Exchange.Models.Databases;
using Synchronization.Contracts.Adapters.Master;

namespace Synchronization.Contracts.Adapters.Databases;

/// <summary>
/// Selects the client account for each call to the two Master services.
/// </summary>
public interface IMasterAdapter
{
	public Task<IReadOnlyList<MasterPublicInfo>> ListMasters(
		string ownerKey,
		CancellationToken cancellationToken = default);

	public Task<string> CreateMaster(
		string ownerKey,
		CreateMasterParam param,
		CancellationToken cancellationToken = default);

	public Task<long> RegisterLocal(
		string ownerKey,
		string masterDatasetKey,
		string localDatasetKey,
		CancellationToken cancellationToken = default);

	public Task UnregisterLocal(
		string ownerKey,
		string masterDatasetKey,
		string localDatasetKey,
		CancellationToken cancellationToken = default);

	public Task DeleteMaster(
		string ownerKey,
		string masterDatasetKey,
		CancellationToken cancellationToken = default);

	public Task<AuthorizationResult> CheckAuthorization(
		string ownerKey,
		string masterDatasetKey,
		string localDatasetKey,
		CancellationToken cancellationToken = default);

	public Task<SynchronizeResponse> Synchronize(
		string ownerKey,
		SynchronizeRequest request,
		CancellationToken cancellationToken = default);

	public Task<DownloadResponse> Download(
		string ownerKey,
		DownloadRequest request,
		CancellationToken cancellationToken = default);

	public Task<AcknowledgeResponse> Acknowledge(
		string ownerKey,
		AcknowledgeRequest request,
		CancellationToken cancellationToken = default);
}
