using Business.Core.Entities;
using DataAccess.Core.Behaviors;
using Microsoft.EntityFrameworkCore;

namespace DataAccess.Core.EntityFramework.Behaviors;

/// <summary>
/// Provides EF Core persistence for a single business entity type.
/// Reads return detached instances directly from the configured DbSet.
/// Writes track the supplied instance until the unit of work saves changes.
/// Setting the entry state avoids traversing the navigation graph.
/// Related entities are persisted through their own repository operations.
/// Derived repositories specify filters, projections and included relationships.
/// The unit of work owns the context, transaction and save boundary.
/// </summary>
public abstract class Repository<TContext, TEntity> : IRepository<TEntity>
	where TContext : DbContext
	where TEntity : class, IBaseEntity
{
	protected TContext Context { get; }
	protected DbSet<TEntity> Entities { get; }

	protected Repository(TContext context)
	{
		Context = context;
		Entities = context.Set<TEntity>();
	}

	public virtual void Add(TEntity entity) => Context.Entry(entity).State = EntityState.Added;

	public virtual void Update(TEntity entity) => Context.Entry(entity).State = EntityState.Modified;

	public virtual async Task<ICollection<TEntity>> GetAll(CancellationToken cancellationToken = default) =>
		await Entities.AsNoTracking().ToListAsync(cancellationToken);

	public virtual Task<TEntity?> GetById(Guid id, CancellationToken cancellationToken = default) =>
		Entities.AsNoTracking().SingleOrDefaultAsync(entity => entity.Id == id, cancellationToken);
}
