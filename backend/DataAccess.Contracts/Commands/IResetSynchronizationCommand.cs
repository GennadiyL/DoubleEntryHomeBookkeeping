namespace DataAccess.Contracts.Commands;

/// <summary>Accepts bookkeeping edits and clears synchronization metadata on the supplied working database.</summary>
public interface IResetSynchronizationCommand
{
	public Task Reset(IAppUnitOfWork unit, CancellationToken cancellationToken = default);
}
