namespace Shared.Contracts.Storage;

/// <summary>
/// Acquires exclusive access to objects identified by their storage names.
/// The caller chooses which operations require protection and owns the returned lock.
/// TryAcquire reports contention immediately. AcquireNamed waits for exclusive access.
/// Cancellation and infrastructure errors propagate instead of reporting contention.
/// Different object names can be acquired independently.
/// Named locks use dedicated resources independent of the protected data.
/// Local names identify application-wide resources within one service provider.
/// </summary>
public interface IStorageLockFactory
{
	/// <summary>
	/// Tries to acquire an object immediately for a caller-managed protected workflow.
	/// A successful lock must be disposed after protected work and cleanup finish.
	/// </summary>
	public Task<IStorageLock?> TryAcquire(string objectName, CancellationToken cancellationToken = default);

	/// <summary>
	/// Waits for a dedicated lock, creating its persistent marker if the provider needs one.
	/// The caller releases the lock by disposing the handle. The marker survives release.
	/// </summary>
	public Task<IStorageLock> AcquireNamed(string objectName, CancellationToken cancellationToken = default);
}
