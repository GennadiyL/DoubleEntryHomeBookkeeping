using Business.Models.Entities;
using Business.Models.Entities.Config;
using Business.Models.Entities.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Storage;
using DataAccess.Contracts;
using Shared.Contracts;

namespace DataAccess.EntityFramework;

/// <summary>
/// Provides Local repository and transaction access for the scoped factory.
/// Uses the common AppDbContext without a role-specific context subclass.
/// The factory fixes the database path before resolving this instance.
/// Repository properties resolve lazily through the current scoped service provider.
/// Every repository participates in the same context and transaction.
/// The factory caches this unit for the current API operation.
/// The factory disposes the context when its API scope ends.
/// Each bookkeeping save advances LastLocalEdit within the same transaction.
/// Metadata writes cannot overwrite the stored timestamp with a stale value.
/// </summary>
internal sealed class LocalUnitOfWork : AppUnitOfWork, ILocalUnitOfWork
{
	private readonly ISharedContext _sharedContext;

	public LocalUnitOfWork(
		AppDbContext context,
		IServiceProvider serviceProvider,
		ISharedContext sharedContext) :
		base(context, serviceProvider)
	{
		_sharedContext = sharedContext;
	}

	public override async Task SaveChanges(CancellationToken cancellationToken = default)
	{
		EntityEntry<LocalConfig>? config = Context.ChangeTracker.Entries<LocalConfig>().SingleOrDefault();
		if (config?.State == EntityState.Added)
		{
			config.Entity.LastLocalEdit = _sharedContext.DateTimeService.UtcNow;
			await base.SaveChanges(cancellationToken);
			return;
		}

		if (!Context.ChangeTracker.Entries().Any(IsBookkeepingChange))
		{
			if (config?.State == EntityState.Modified)
			{
				config.Property(row => row.LastLocalEdit).IsModified = false;
			}
			await base.SaveChanges(cancellationToken);
			return;
		}

		await using IDbContextTransaction? transaction = Database.CurrentTransaction is null
			? await Database.BeginTransactionAsync(cancellationToken)
			: null;
		await AdvanceLastLocalEdit(config, cancellationToken);
		await base.SaveChanges(cancellationToken);
		if (transaction is not null)
		{
			await transaction.CommitAsync(cancellationToken);
		}
	}

	private static bool IsBookkeepingChange(EntityEntry entry) =>
		entry.State is EntityState.Added or EntityState.Modified or EntityState.Deleted &&
		entry.Entity is ITrackedEntity or TemplateEntry or TransactionEntry;

	private async Task AdvanceLastLocalEdit(EntityEntry<LocalConfig>? config, CancellationToken cancellationToken)
	{
		LocalConfig stored = await Context.Set<LocalConfig>().AsNoTracking().SingleAsync(cancellationToken);
		config ??= Context.Attach(stored);
		DateTime now = _sharedContext.DateTimeService.UtcNow;
		PropertyEntry<LocalConfig, DateTime> edit = config.Property(row => row.LastLocalEdit);
		edit.CurrentValue = now > stored.LastLocalEdit ? now : stored.LastLocalEdit.AddTicks(1);
		edit.IsModified = true;
	}
}
