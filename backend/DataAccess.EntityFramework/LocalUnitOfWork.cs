using Business.Models.Entities;
using Business.Models.Entities.Config;
using Business.Models.Entities.Interfaces;
using Business.Models.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Storage;
using DataAccess.Contracts;
using DataAccess.EntityFramework.Utils;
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
		using IDisposable write = LocalDatabaseLock.ProtectInstallation(_sharedContext, Database.GetDbConnection().DataSource);
		EntityEntry<LocalConfig>? config = Context.ChangeTracker.Entries<LocalConfig>().SingleOrDefault();
		if (config?.State == EntityState.Added)
		{
			config.Entity.LastLocalEdit = _sharedContext.DateTimeService.UtcNow;
			await base.SaveChanges(cancellationToken);
			return;
		}

		if (!Context.ChangeTracker.Entries().Any(IsBookkeepingChange) && !await IsDisconnect(cancellationToken))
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
		bool purge = await Context.Set<SystemConfig>().AnyAsync(row => row.MasterDatasetKey == null, cancellationToken)
			&& AcceptStandaloneEdits();
		await base.SaveChanges(cancellationToken);
		if (purge)
		{
			// Complete FK moves (for example CombineAccounts) before removing the source.
			await TrackingSql.Purge(
				Database,
				long.MaxValue,
				cancellationToken);
		}
		if (transaction is not null)
		{
			await transaction.CommitAsync(cancellationToken);
		}
	}

	private async Task<bool> IsDisconnect(CancellationToken cancellationToken) =>
		Context.ChangeTracker.Entries<SystemConfig>().Any(entry =>
			entry.State == EntityState.Modified && entry.Entity.MasterDatasetKey is null && entry.Entity.OwnerKey is null)
		&& await Context.Set<SystemConfig>().AnyAsync(row => row.MasterDatasetKey != null, cancellationToken);

	private bool AcceptStandaloneEdits()
	{
		bool purge = false;
		foreach (EntityEntry<ITrackedEntity> entry in Context.ChangeTracker.Entries<ITrackedEntity>()
			.Where(entry => entry.State is EntityState.Added or EntityState.Modified).ToList())
		{
			if (entry.Entity.DeleteRevision.HasValue)
			{
				purge = true;
				continue;
			}
			entry.Entity.EditRevision = 0;
			entry.Entity.ModificationType = ModificationType.None;
		}
		return purge;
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
