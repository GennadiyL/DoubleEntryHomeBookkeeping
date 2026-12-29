using Business.Models.Entities.Config;
using DataAccess.Contracts;
using DataAccess.Contracts.Commands;
using DataAccess.Core.Entities;

namespace Synchronization.Impl.Operations.LocalDataset;

/// <summary>
/// Returns a linked Local to standalone use.
/// Explicit disconnection and definitive server removal share the same transaction.
/// The Local key selects the database independently of the current workspace.
/// Clearing the link and accepting pending edits commit together.
/// Closing the unit releases the cached context even on failure.
/// </summary>
internal sealed class LocalDatasetOperation : ILocalDatasetOperation
{
	private readonly IUnitOfWorkFactory _factory;
	private readonly IResetSynchronizationCommand _reset;

	public LocalDatasetOperation(IUnitOfWorkFactory factory, IResetSynchronizationCommand reset)
	{
		_factory = factory;
		_reset = reset;
	}

	public async Task Detach(string localDatasetKey, CancellationToken cancellationToken = default)
	{
		ILocalUnitOfWork unit = _factory.CreateLocal(localDatasetKey);
		try
		{
			await using IUnitOfWorkTransaction transaction = await unit.BeginTransaction(cancellationToken);
			SystemConfig system = (await unit.SystemConfigRepo.GetAll(cancellationToken)).Single();
			system.MasterDatasetKey = null;
			system.OwnerKey = null;
			system.CurrentRevision = 0;
			unit.SystemConfigRepo.Update(system);
			await _reset.Reset(unit, cancellationToken);
			await unit.SaveChanges(cancellationToken);
			await unit.CommitTransaction(transaction, cancellationToken);
		}
		finally
		{
			await _factory.CloseLocal(localDatasetKey);
		}
	}
}
