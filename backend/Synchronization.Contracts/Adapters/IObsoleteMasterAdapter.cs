using Business.Models.Enums;
using Exchange.Models.Setups;
using Synchronization.Contracts.Adapters.Master;

namespace Synchronization.Contracts.Adapters;

/// <summary>
/// Defines the provider-independent Master boundary for Setup and Synchronization.
/// Local folder Setup runs without credentials. Remote hosts enforce their authorization rules.
/// Setup shares its exchange records directly. Synchronization maps separate adapter and service records.
/// The business service validates registration state, schema and synchronization rules.
/// Synchronization deduplicates captured batches using their immutable identities.
/// Download returns a consistent snapshot independently of a preceding synchronization.
/// Snapshot metadata identifies the actual revision represented by its bytes.
/// Acknowledgement records successful installation rather than completed downloading.
/// Registration is separate from creation and precedes the initial download.
/// </summary>
[Obsolete("Use Synchronization.Contracts.Adapters.Databases.IMasterAdapter.")]
public interface IObsoleteMasterAdapter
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

	/// <summary>
	/// Checks provider authorization before new Local changes are captured.
	/// Missing, expired or rejected tokens return LoginRequired; valid authorization returns Authorized.
	/// Network and server failures use MasterRequestException; cancellation and dataset access denial remain exceptions.
	/// Every protected provider request must independently enforce authorization afterward.
	/// </summary>
	public Task<AuthorizationResult> CheckAuthorization(
		string masterDatasetKey,
		string localDatasetKey,
		CancellationToken cancellationToken = default);

	/// <summary>
	/// Processes every submitted batch in order, skipping batches already applied, and returns
	/// the Master revision observed after processing.
	/// Holds exclusive access for the complete call; an occupied Master is rejected before database access rather than queued.
	/// Caller cancellation or loss of ownership stops processing and releases access after transaction cleanup.
	/// Successful completion confirms all submitted batches are applied; an error may follow committed earlier batches,
	/// which retries must deduplicate.
	/// </summary>
	public Task<SynchronizeResponse> Synchronize(SynchronizeRequest request, CancellationToken cancellationToken = default);

	/// <summary>
	/// Opens the latest consistent Master snapshot selected when this call creates the snapshot;
	/// its revision must meet the requested minimum.
	/// No preceding Synchronize call or transfer descriptor is required. The caller owns and disposes the returned stream.
	/// Client must preserve unsynchronized work in its database and pending JSON before installing a replacement.
	/// </summary>
	public Task<DownloadResponse> Download(DownloadRequest request, CancellationToken cancellationToken = default);

	/// <summary>
	/// Records the revision successfully installed by Local and the Master acknowledgement time,
	/// and returns whether acknowledgement succeeded.
	/// Repeated acknowledgements are idempotent; older receipts must not decrease SyncRevision.
	/// </summary>
	public Task<AcknowledgeResponse> Acknowledge(AcknowledgeRequest request, CancellationToken cancellationToken = default);
}
