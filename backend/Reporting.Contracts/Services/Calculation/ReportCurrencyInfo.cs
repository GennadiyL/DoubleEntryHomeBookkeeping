namespace Reporting.Contracts.Services.Calculation;

/// <summary>
/// Describes a shared currency column in report tables.
/// CurrencyId identifies the currency catalog element.
/// Code supplies its display and export label.
/// IsBase identifies the mandatory base currency column.
/// The result orders currencies according to the catalog.
/// All classification tables use the same currency columns.
/// Unused currencies have zero amounts in individual tables.
/// This descriptor contains no exchange rate or monetary amount.
/// </summary>
public record ReportCurrencyInfo
{
	public Guid CurrencyId { get; set; }
	public required string Code { get; set; }
	public bool IsBase { get; set; }
}
