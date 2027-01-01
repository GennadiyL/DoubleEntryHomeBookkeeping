namespace Shared.Contracts.Storage;

/// <summary>
/// Acquires exclusive access to objects identified by their storage names.
/// The caller chooses which operations require protection and owns the returned lock.
/// A competing caller waits for ownership or cancellation.
/// Cancellation and infrastructure errors propagate instead of reporting contention.
/// Different object names can be acquired independently.
/// Named locks use dedicated resources independent of the protected data.
/// Local names identify application-wide resources within one service provider.
/// </summary>
public interface IStorageLockFactory
{
	/// <summary>
	/// Waits for a dedicated lock, creating its persistent marker if the provider needs one.
	/// The caller releases the lock by disposing the handle. The marker survives release.
	/// </summary>
	public Task<IStorageLock> Acquire(string objectName, CancellationToken cancellationToken = default);
}
