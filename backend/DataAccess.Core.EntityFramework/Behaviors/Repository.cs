using Business.Core.Entities;
using DataAccess.Core.Behaviors;
using Microsoft.EntityFrameworkCore;

namespace DataAccess.Core.EntityFramework.Behaviors;

/// <summary>
/// Provides EF Core persistence for a single business entity type.
/// Reads return detached instances directly from the configured DbSet.
/// Writes capture scalar values and foreign keys at the time of the call.
/// The caller's object graph stays detached from the context.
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

	protected TEntity CopyScalarValues(TEntity entity)
	{
		ArgumentNullException.ThrowIfNull(entity);
		return (TEntity)Context.Entry(entity).CurrentValues.ToObject();
	}

	public virtual void Add(TEntity entity) => Entities.Add(CopyScalarValues(entity));

	public virtual void Update(TEntity entity) => Entities.Update(CopyScalarValues(entity));

	public virtual async Task<ICollection<TEntity>> GetAll(CancellationToken cancellationToken = default) =>
		await Entities.AsNoTracking().ToListAsync(cancellationToken);

	public virtual Task<TEntity?> GetById(Guid id, CancellationToken cancellationToken = default) =>
		Entities.AsNoTracking().SingleOrDefaultAsync(entity => entity.Id == id, cancellationToken);

	public virtual ICollection<TEntity> GetAllSync() => Entities.AsNoTracking().ToList();

	public virtual TEntity? GetByIdSync(Guid id) =>
		Entities.AsNoTracking().SingleOrDefault(entity => entity.Id == id);
}
