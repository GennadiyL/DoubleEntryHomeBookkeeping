using DataAccess.Core.Entities;
using DataAccess.Core.EntityFramework.Contracts;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace DataAccess.Core.EntityFramework.Entities;

/// <summary>
/// Owns the context for the lifetime of a single unit of work.
/// Resolves repository factories on first access and caches each repository per context.
/// Both disposal paths release the context once, including after rollback.
/// Coordinates saves and database transaction lifecycles for a DbContext.
/// Application-specific units of work derive from it and expose repository contracts.
/// It wraps Entity Framework transactions behind IUnitOfWork and IUnitOfWorkTransaction.
/// It does not define domain repositories or provider-specific configuration.
/// </summary>
public abstract class UnitOfWork<TContext> : IUnitOfWork, IEntityFrameworkUnitOfWork, IDisposable, IAsyncDisposable
	where TContext : DbContext
{
	private readonly IServiceProvider _serviceProvider;
	private readonly Dictionary<Type, object> _repositories = new();
	private bool _disposed;

	protected UnitOfWork(TContext context, IServiceProvider serviceProvider)
	{
		Context = context;
		_serviceProvider = serviceProvider;
	}

	protected TContext Context { get; }

	public DatabaseFacade Database => Context.Database;

	protected TRepository GetRepository<TRepository>() where TRepository : class
	{
		ObjectDisposedException.ThrowIf(_disposed, this);
		if (!_repositories.TryGetValue(typeof(TRepository), out object? repository))
		{
			Func<TContext, TRepository> create = _serviceProvider.GetRequiredService<Func<TContext, TRepository>>();
			repository = create(Context);
			_repositories.Add(typeof(TRepository), repository);
		}
		return (TRepository)repository;
	}

	public void Dispose()
	{
		if (_disposed)
		{
			return;
		}
		_disposed = true;
		_repositories.Clear();
		Context.Dispose();
		GC.SuppressFinalize(this);
	}

	public async ValueTask DisposeAsync()
	{
		if (_disposed)
		{
			return;
		}
		_disposed = true;
		_repositories.Clear();
		await Context.DisposeAsync();
		GC.SuppressFinalize(this);
	}

	public async Task<IUnitOfWorkTransaction> BeginTransaction(CancellationToken cancellationToken = default)
	{
		IDbContextTransaction transaction =
			await Context.Database.BeginTransactionAsync(cancellationToken);

		return new UnitOfWorkTransaction(Context, transaction);
	}

	public async Task CommitTransaction(
		IUnitOfWorkTransaction transaction,
		CancellationToken cancellationToken = default)
	{
		UnitOfWorkTransaction unitOfWorkTransaction = GetTransaction(transaction);

		await unitOfWorkTransaction.Commit(cancellationToken);
		await unitOfWorkTransaction.DisposeAsync();
	}

	public async Task RollbackTransaction(
		IUnitOfWorkTransaction transaction,
		CancellationToken cancellationToken = default)
	{
		UnitOfWorkTransaction unitOfWorkTransaction = GetTransaction(transaction);

		try
		{
			await unitOfWorkTransaction.Rollback(cancellationToken);
		}
		finally
		{
			try
			{
				await unitOfWorkTransaction.DisposeAsync();
			}
			finally
			{
				await DisposeAsync();
			}
		}
	}

	public virtual async Task SaveChanges(CancellationToken cancellationToken = default)
	{
		await Context.SaveChangesAsync(cancellationToken);
		Context.ChangeTracker.Clear();
	}

	private UnitOfWorkTransaction GetTransaction(IUnitOfWorkTransaction transaction)
	{
		if (transaction is not UnitOfWorkTransaction unitOfWorkTransaction || !unitOfWorkTransaction.BelongsTo(Context))
		{
			throw new ArgumentException("The transaction does not belong to this unit of work.", nameof(transaction));
		}

		return unitOfWorkTransaction;
	}
}
