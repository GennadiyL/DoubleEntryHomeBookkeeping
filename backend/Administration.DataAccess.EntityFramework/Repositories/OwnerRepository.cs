using Administration.DataAccess.Contracts.Repositories;
using Business.Models.Entities.Administration;
using DataAccess.Core.EntityFramework.Behaviors;
using Microsoft.EntityFrameworkCore;

namespace Administration.DataAccess.EntityFramework.Repositories;

/// <summary>
/// Provides Owner persistence for the scoped administration unit of work.
/// The caller supplies the identity used for each lookup.
/// Owner keys come from the validated tenant.
/// Reads execute on the server without tracking results.
/// Inserts are staged until SaveChanges.
/// Concurrent insert conflicts propagate to the caller.
/// The calling service owns transaction and retry decisions.
/// </summary>
internal sealed class OwnerRepository : Repository<AdministrationDbContext, Owner>, IOwnerRepository
{
	public OwnerRepository(AdministrationDbContext context) : base(context)
	{
	}

	public Task<Owner?> GetByOwnerKey(string ownerKey, CancellationToken cancellationToken = default) =>
		Entities.AsNoTracking().SingleOrDefaultAsync(row => row.OwnerKey == ownerKey, cancellationToken);
}
