namespace Synchronization.Impl.Services;

/// <summary>
/// Serializes Setup changes and synchronization attempts within the single-instance Local application.
/// Shared across dependency scopes so concurrent calls cannot recapture pending work.
/// Waiting callers may cancel without interrupting the active attempt.
/// The workflow releases ownership after every result or exception.
/// Database transactions remain responsible for crash-safe persistence.
/// This gate does not authorize business editing during synchronization.
/// The host continues to block editing while the workflow is active.
/// Dependency injection owns the gate and disposes its semaphore at shutdown.
/// </summary>
internal sealed class SynchronizationGate : IDisposable
{
	private readonly SemaphoreSlim _semaphore = new(1, 1);

	public async Task<IDisposable> Enter(CancellationToken token)
	{
		await _semaphore.WaitAsync(token);
		return new Releaser(_semaphore);
	}

	public void Dispose() => _semaphore.Dispose();

	private sealed class Releaser : IDisposable
	{
		private SemaphoreSlim? _semaphore;

		public Releaser(SemaphoreSlim semaphore)
		{
			_semaphore = semaphore;
		}

		public void Dispose() => Interlocked.Exchange(ref _semaphore, null)?.Release();
	}
}
