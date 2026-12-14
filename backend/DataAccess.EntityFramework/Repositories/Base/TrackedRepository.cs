using Business.Models.Constants;
using Business.Core.Entities;
using Business.Models.Entities.Interfaces;
using Business.Models.Enums;
using DataAccess.Contracts.Repositories.Base;
using DataAccess.Core.EntityFramework.Behaviors;
using Microsoft.EntityFrameworkCore;

namespace DataAccess.EntityFramework.Repositories.Base;

/// <summary>
/// Implements database-side selection and bulk acceptance of tracked entities.
/// Keeps synchronization metadata dependencies outside the generic Core repository.
/// New rows qualify by their null edit revision regardless of flags.
/// Existing rows qualify through any uncaptured modification flags.
/// Local deletion markers qualify independently of edit flags.
/// Derived aggregate repositories extend the query with owned entry loading.
/// Results are detached business entities from one database query.
/// Bulk acceptance clears flags and assigns zero to all captured new rows, including deleted creations.
/// Bulk deletion removes local deletion markers using the configured database cascades.
/// The caller owns durability, dependency ordering, transaction lifetime and tracking-scope freshness.
/// </summary>
internal abstract class TrackedRepository<TEntity> : Repository<AppDbContext, TEntity>, ITrackedRepository<TEntity>
	where TEntity : class, IBaseEntity, ITrackedEntity
{
	protected TrackedRepository(AppDbContext context) : base(context)
	{
	}

	protected IQueryable<TEntity> Changes => Entities.AsNoTracking().Where(entity =>
		entity.EditRevision == null ||
		entity.DeleteRevision == AppValues.LocalDeleteRevision ||
		entity.ModificationType != ModificationType.None);

	public virtual async Task<ICollection<TEntity>> GetChanges(CancellationToken cancellationToken = default)
	{
		return await Changes.ToListAsync(cancellationToken);
	}

	public Task<int> HardDelete(CancellationToken cancellationToken = default) =>
		Entities.Where(entity => entity.DeleteRevision == AppValues.LocalDeleteRevision)
			.ExecuteDeleteAsync(cancellationToken);

	public Task<int> AcceptChanges(CancellationToken cancellationToken = default) =>
		Changes.ExecuteUpdateAsync(setters => setters
			.SetProperty(entity => entity.EditRevision,
				entity => entity.EditRevision ?? 0L)
			.SetProperty(entity => entity.ModificationType,
				ModificationType.None), cancellationToken);
}
