namespace Shared.Contracts.Storage;

/// <summary>
/// Provides asynchronous object storage independent of the application domain.
/// The factory supplies connection settings; operations use object names relative to that fixed location.
/// Streams are read or written from their current positions and remain caller-owned.
/// Optional locks remain caller-owned; operations observe caller cancellation and ownership loss.
/// Azure operations apply the supplied lock's lease identity; Local locking is cooperative.
/// Operations propagate access and storage failures, including an unavailable root or container.
/// </summary>
public interface IStorageProcessor
{
	/// <summary>
	/// Matches the entire relative object name using ordinal, case-sensitive comparison.
	/// Names use forward slashes. The wildcard * matches zero or more characters and ? matches one.
	/// Both wildcards can match a slash, so *.db includes nested objects.
	/// An accessible location with no matches returns an empty list. Access errors propagate.
	/// </summary>
	public Task<IReadOnlyList<string>> List(string searchPattern, CancellationToken cancellationToken = default);

	/// <summary>
	/// Copies an existing object into a writable destination stream without closing it.
	/// A missing object throws; failed reads may leave partial data in the destination.
	/// </summary>
	public Task Read(
		string objectName,
		Stream destination,
		IStorageLock? storageLock = null,
		CancellationToken cancellationToken = default);

	/// <summary>
	/// Atomically publishes the readable source stream from its current position and leaves it open.
	/// With overwrite disabled, publication fails if the destination exists at commit time.
	/// With overwrite enabled, publication creates or replaces the object in one step.
	/// Failure or cancellation before publication leaves the destination unchanged.
	/// Readers never see partial content at the destination. Local parent directories must already exist.
	/// </summary>
	public Task Write(
		string objectName,
		Stream source,
		bool overwrite,
		IStorageLock? storageLock = null,
		CancellationToken cancellationToken = default);

	/// <summary>
	/// Deletes an object. An already missing object is a successful no-op.
	/// </summary>
	public Task Delete(
		string objectName,
		IStorageLock? storageLock = null,
		CancellationToken cancellationToken = default);

	/// <summary>
	/// Returns false only when the object is missing; access and storage failures propagate.
	/// </summary>
	public Task<bool> Exists(
		string objectName,
		IStorageLock? storageLock = null,
		CancellationToken cancellationToken = default);
}
