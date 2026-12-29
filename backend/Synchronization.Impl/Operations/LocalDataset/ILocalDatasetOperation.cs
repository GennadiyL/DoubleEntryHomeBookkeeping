namespace Synchronization.Impl.Operations.LocalDataset;

/// <summary>
/// Detaches a Local from its Master while preserving its identity and bookkeeping data.
/// The caller decides when disconnection is authorized.
/// The operation only updates the local database.
/// Any notification to the former Master belongs to the caller.
/// </summary>
internal interface ILocalDatasetOperation
{
	public Task Detach(string localDatasetKey, CancellationToken cancellationToken = default);
}
