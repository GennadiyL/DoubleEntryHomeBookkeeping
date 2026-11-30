namespace Reporting.Contracts.Services.Calculation;

/// <summary>
/// Contains one calculated original-currency amount.
/// CurrencyId links the cell to the shared currency columns.
/// Amount is a signed net value for the owning result row.
/// The value can represent movement or a balance.
/// The owning row determines the meaning of the amount.
/// A real zero remains distinct from an absent base total.
/// This record is a result cell rather than a transaction entry.
/// No currency conversion or persistence behavior is included.
/// </summary>
public record ReportAmountInfo
{
	public Guid CurrencyId { get; set; }
	public decimal Amount { get; set; }
}
