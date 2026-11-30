namespace Reporting.Contracts.Services.Calculation;

/// <summary>
/// Contains one calculated movement, balance or total row in a result table.
/// Type determines the row label and presentation independently of its text.
/// Start is set for Turnover period rows and is absent for Balance rows.
/// End is a Turnover period end or the date of a Balance period valuation.
/// Supporting balance and total rows leave the date fields absent.
/// Daily Turnover rows have equal Start and End but display a single date.
/// Amounts contain one original-currency cell for each shared currency column.
/// BaseAmount is null for Turnover opening and closing rows, not for real zero.
/// </summary>
public record ReportRowInfo
{
	public ReportRowType Type { get; set; }
	public DateOnly? Start { get; set; }
	public DateOnly? End { get; set; }
	public List<ReportAmountInfo> Amounts { get; } = new();
	public decimal? BaseAmount { get; set; }
}
