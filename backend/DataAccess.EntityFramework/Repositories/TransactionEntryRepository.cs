using Business.Models.Entities;
using DataAccess.Contracts.Dtos.Reporting;
using Business.Models.Enums;
using DataAccess.Contracts.Repositories;
using DataAccess.Core.EntityFramework.Behaviors;
using Microsoft.EntityFrameworkCore;

namespace DataAccess.EntityFramework.Repositories;

internal sealed class TransactionEntryRepository : Repository<AppDbContext, TransactionEntry>, ITransactionEntryRepository
{
	public TransactionEntryRepository(AppDbContext context) : base(context)
	{
	}

	public Task<List<ReportAccountBalanceInfo>> GetOpeningForReport(
		ICollection<Guid> accountIds,
		DateTime before,
		CancellationToken cancellationToken = default) =>
		Context.Set<Account>().AsNoTracking().Where(account => accountIds.Contains(account.Id))
			.Select(account => new ReportAccountBalanceInfo
			{
				AccountId = account.Id,
				Amount = Entities.Where(entry => entry.AccountId == account.Id &&
					entry.Transaction.DeleteRevision == null && entry.Transaction.State == TransactionState.Confirmed &&
					entry.Transaction.DateTime < before)
					.OrderByDescending(entry => entry.Transaction.DateTime)
					.ThenByDescending(entry => entry.TransactionId).ThenByDescending(entry => entry.Position)
					.Select(entry => (decimal?)entry.CumulativeAmount).FirstOrDefault() ?? 0m
			}).ToListAsync(cancellationToken);

	public Task<List<ReportEntryInfo>> GetEntriesForReport(
		ICollection<Guid> accountIds,
		DateTime from,
		DateTime? before,
		CancellationToken cancellationToken = default) =>
		Entities.AsNoTracking().Where(entry => accountIds.Contains(entry.AccountId) &&
			entry.Transaction.DeleteRevision == null && entry.Transaction.State == TransactionState.Confirmed &&
			entry.Transaction.DateTime >= from && (!before.HasValue || entry.Transaction.DateTime < before.Value))
			.OrderBy(entry => entry.Transaction.DateTime).ThenBy(entry => entry.TransactionId).ThenBy(entry => entry.Position)
			.Select(entry => new ReportEntryInfo
			{
				AccountId = entry.AccountId, DateTime = entry.Transaction.DateTime,
				Amount = entry.Amount, Rate = entry.Rate, CumulativeAmount = entry.CumulativeAmount
			}).ToListAsync(cancellationToken);

	public Task<DateTime?> GetFirstConfirmedDate(ICollection<Guid> accountIds, CancellationToken cancellationToken = default) =>
		Entities.AsNoTracking().Where(entry => accountIds.Contains(entry.AccountId) &&
			entry.Transaction.DeleteRevision == null && entry.Transaction.State == TransactionState.Confirmed)
			.Select(entry => (DateTime?)entry.Transaction.DateTime).MinAsync(cancellationToken);

	public async Task<ICollection<TransactionEntry>> GetByAccountId(Guid accountId, CancellationToken cancellationToken = default) =>
		await Entities.AsNoTracking()
			.Where(entry => entry.AccountId == accountId).ToListAsync(cancellationToken);

	public Task<bool> HasByAccountId(Guid accountId, CancellationToken cancellationToken = default) =>
		Entities.AsNoTracking().AnyAsync(entry => entry.AccountId == accountId, cancellationToken);

	public async Task<ICollection<TransactionEntry>> GetByTransactionId(Guid transactionId, CancellationToken cancellationToken = default) =>
		await Entities.AsNoTracking()
			.Where(entry => entry.TransactionId == transactionId).ToListAsync(cancellationToken);

	public Task RemoveRange(IEnumerable<TransactionEntry> entries, CancellationToken cancellationToken = default)
	{
		cancellationToken.ThrowIfCancellationRequested();
		foreach (TransactionEntry entry in entries)
		{
			Context.Entry(entry).State = EntityState.Deleted;
		}
		return Task.CompletedTask;
	}

	public Task<decimal?> GetPrevious(Guid accountId, DateTime beforeDateTime, CancellationToken cancellationToken = default) =>
		Entities.AsNoTracking()
			.Where(entry => entry.AccountId == accountId && entry.Transaction.DeleteRevision == null &&
				entry.Transaction.State == TransactionState.Confirmed && entry.Transaction.DateTime < beforeDateTime)
			.OrderByDescending(entry => entry.Transaction.DateTime)
			.ThenByDescending(entry => entry.TransactionId).ThenByDescending(entry => entry.Position)
			.Select(entry => (decimal?)entry.CumulativeAmount).FirstOrDefaultAsync(cancellationToken);
}
