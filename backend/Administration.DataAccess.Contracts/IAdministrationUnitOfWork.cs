using Administration.DataAccess.Contracts.Repositories;
using DataAccess.Core.Entities;

namespace Administration.DataAccess.Contracts;

/// <summary>
/// Coordinates registry writes in a single administrative transaction.
/// </summary>
public interface IAdministrationUnitOfWork : IUnitOfWork, IAsyncDisposable
{
	public IOwnerRepository OwnerRepo { get; }
	public IMasterRepository MasterRepo { get; }
	public IDeletedMasterRepository DeletedMasterRepo { get; }
}
