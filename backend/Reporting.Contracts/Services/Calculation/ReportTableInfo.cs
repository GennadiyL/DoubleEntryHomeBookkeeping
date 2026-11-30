namespace Reporting.Contracts.Services.Calculation;

/// <summary>
/// Contains one classification table or the combined result table.
/// Type distinguishes classification and combined tables.
/// ClassificationId identifies the selected classification element.
/// An unassigned classification has no ClassificationId.
/// Combined tables also have no ClassificationId and use their own Type.
/// Label supplies the readable title without ancestor paths.
/// Rows contain supporting balances, period values and applicable totals.
/// The table is transient and carries no transaction drill-through data.
/// </summary>
public record ReportTableInfo
{
	public ReportTableType Type { get; set; }
	public Guid? ClassificationId { get; set; }
	public required string Label { get; set; }
	public List<ReportRowInfo> Rows { get; } = new();
}
