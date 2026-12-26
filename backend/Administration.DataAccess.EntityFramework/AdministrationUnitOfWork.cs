using Administration.DataAccess.Contracts;
using Administration.DataAccess.Contracts.Repositories;
using DataAccess.Core.EntityFramework.Entities;

namespace Administration.DataAccess.EntityFramework;

/// <summary>
/// Coordinates registry changes within one dependency scope.
/// All repositories use the same administration context.
/// The base class creates and caches repositories for this context.
/// SaveChanges persists staged inserts and clears tracked instances.
/// Conditional mutations participate in the current transaction immediately.
/// The caller controls transaction boundaries and retry decisions.
/// Disposal releases the context without committing outstanding work.
/// </summary>
internal sealed class AdministrationUnitOfWork : UnitOfWork<AdministrationDbContext>, IAdministrationUnitOfWork
{
	public AdministrationUnitOfWork(AdministrationDbContext context, IServiceProvider serviceProvider) :
		base(context, serviceProvider)
	{
	}

	public IOwnerRepository OwnerRepo => GetRepository<IOwnerRepository>();
	public IMasterRepository MasterRepo => GetRepository<IMasterRepository>();
	public IDeletedMasterRepository DeletedMasterRepo => GetRepository<IDeletedMasterRepository>();
}
