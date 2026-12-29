namespace DataAccess.Contracts.Commands;

/// <summary>Removes Master deletion markers through the inclusive acknowledged revision.</summary>
public interface IPurgeDeletedCommand
{
	public Task<int> Purge(
		IMasterUnitOfWork unit,
		long revision,
		CancellationToken cancellationToken = default);
}
