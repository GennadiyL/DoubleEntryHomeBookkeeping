using Business.Contracts.Services.Currencies;

namespace Business.Impl.Services;

/// <summary>
/// Shares the validated currency list within one application provider.
/// Serializes first access from concurrent Setup and Business scopes.
/// Stores a read-only view over immutable catalog records.
/// Releases the loading delegate immediately after invocation.
/// No scope or file service is retained between calls.
/// An unsuccessful load permits a subsequent retry.
/// </summary>
internal sealed class CurrencyCatalogCache : IDisposable
{
	private readonly SemaphoreSlim _gate = new(1, 1);
	private IReadOnlyList<CurrencyProfile>? _profiles;

	public async Task<IReadOnlyList<CurrencyProfile>> GetOrLoad(
		Func<CancellationToken, Task<List<CurrencyProfile>>> load,
		CancellationToken cancellationToken)
	{
		await _gate.WaitAsync(cancellationToken);
		try
		{
			return _profiles ??= (await load(cancellationToken)).AsReadOnly();
		}
		finally
		{
			_gate.Release();
		}
	}

	public void Dispose() => _gate.Dispose();
}
