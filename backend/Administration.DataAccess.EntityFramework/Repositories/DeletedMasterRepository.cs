using Administration.DataAccess.Contracts.Repositories;
using Business.Models.Entities.Administration;
using DataAccess.Core.EntityFramework.Behaviors;
using Microsoft.EntityFrameworkCore;

namespace Administration.DataAccess.EntityFramework.Repositories;

/// <summary>
/// Provides DeletedMaster persistence for the scoped administration unit of work.
/// The caller supplies the identity used for each lookup.
/// Deletion evidence retains the original owner and publication key.
/// Reads execute on the server without tracking results.
/// Inserts are staged until SaveChanges.
/// Concurrent insert conflicts propagate to the caller.
/// The calling service owns transaction and retry decisions.
/// </summary>
internal sealed class DeletedMasterRepository : Repository<AdministrationDbContext, DeletedMaster>, IDeletedMasterRepository
{
	public DeletedMasterRepository(AdministrationDbContext context) : base(context)
	{
	}

	public Task<bool> Exists(
		Guid ownerId,
		Guid masterId,
		CancellationToken cancellationToken = default) =>
		Entities.AnyAsync(row => row.OwnerId == ownerId && row.Id == masterId, cancellationToken);
}
