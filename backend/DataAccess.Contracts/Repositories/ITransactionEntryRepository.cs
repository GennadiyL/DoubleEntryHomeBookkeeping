using DataAccess.Contracts.Dtos.Reporting;
using Business.Models.Entities;
using DataAccess.Core.Behaviors;

namespace DataAccess.Contracts.Repositories;

public interface ITransactionEntryRepository : IRepository<TransactionEntry>
{
	public Task<List<ReportAccountBalanceInfo>> GetOpeningForReport(
		ICollection<Guid> accountIds,
		DateTime before,
		CancellationToken cancellationToken = default);

	public Task<List<ReportEntryInfo>> GetEntriesForReport(
		ICollection<Guid> accountIds,
		DateTime from,
		DateTime? before,
		CancellationToken cancellationToken = default);

	public Task<DateTime?> GetFirstConfirmedDate(ICollection<Guid> accountIds, CancellationToken cancellationToken = default);

	public Task<ICollection<TransactionEntry>> GetByAccountId(Guid accountId, CancellationToken cancellationToken = default);
	public Task<bool> HasByAccountId(Guid accountId, CancellationToken cancellationToken = default);
	public Task<ICollection<TransactionEntry>> GetByTransactionId(Guid transactionId, CancellationToken cancellationToken = default);
	public Task<decimal?> GetPrevious(Guid accountId, DateTime beforeDateTime, CancellationToken cancellationToken = default);
	public Task RemoveRange(IEnumerable<TransactionEntry> entries, CancellationToken cancellationToken = default);
}
