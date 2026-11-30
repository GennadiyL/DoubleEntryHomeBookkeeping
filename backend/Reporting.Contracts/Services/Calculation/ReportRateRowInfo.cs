namespace Reporting.Contracts.Services.Calculation;

/// <summary>
/// Contains reference rates for one Balance valuation date.
/// Date is the effective opening or period-end valuation date.
/// Rates follow the shared non-base currency column order.
/// Every rate converts its currency into the base currency.
/// The opening date precedes the effective report start date.
/// The final date respects a clipped report end date.
/// Base-only reports omit the reference rate table.
/// The row is transient and reused by display and export.
/// </summary>
public record ReportRateRowInfo
{
	public DateOnly Date { get; set; }
	public List<ReportRateInfo> Rates { get; } = new();
}
