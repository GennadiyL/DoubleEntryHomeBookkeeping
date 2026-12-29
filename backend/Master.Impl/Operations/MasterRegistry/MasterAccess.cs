using Shared.Contracts.Storage;

namespace Master.Impl.Operations.MasterRegistry;

/// <summary>
/// Keeps the authenticated identity and lock together for one Master service call.
/// The service owns disposal after all nested work and temporary file cleanup.
/// Token observes both caller cancellation and loss of storage ownership.
/// OwnershipToken allows recovery after caller cancellation while ownership remains valid.
/// An Owner lease covers the workflow and belongs only to its dedicated lock object.
/// Only legacy calls can pass a main database lock to the storage processor.
/// Legacy downloads have no lease and use the request token alone.
/// </summary>
internal sealed class MasterAccess : IAsyncDisposable
{
	private readonly IStorageLock? _lease;
	private readonly CancellationTokenSource? _linked;

	public MasterAccess(
		IStorageLock? lease,
		string? ownerKey,
		CancellationToken token)
	{
		_lease = lease;
		OwnerKey = ownerKey;
		if (OwnershipToken.CanBeCanceled)
		{
			_linked = CancellationTokenSource.CreateLinkedTokenSource(token, OwnershipToken);
		}
		Token = _linked?.Token ?? token;
	}

	public string? OwnerKey { get; }
	public CancellationToken Token { get; }
	public CancellationToken OwnershipToken => _lease?.CancellationToken ?? CancellationToken.None;
	public IStorageLock? MasterLock => OwnerKey is null ? _lease : null;

	public ValueTask DisposeAsync()
	{
		_linked?.Dispose();
		return _lease?.DisposeAsync() ?? ValueTask.CompletedTask;
	}
}
