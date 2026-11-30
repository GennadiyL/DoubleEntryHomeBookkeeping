namespace Reporting.Contracts.Services.Calculation;

/// <summary>
/// Identifies the semantic role of a calculated report row.
/// Undefined represents an unset value.
/// OpeningBalance precedes period movement or valuation rows.
/// Period represents one calendar interval or valuation date.
/// TotalTurnover summarizes movement across the selected range.
/// ClosingBalance follows the Turnover total.
/// The row kind controls labels and applicable date fields.
/// Explicit values remain stable for numeric serialization.
/// </summary>
public enum ReportRowType
{
	Undefined = 0,
	OpeningBalance = 1,
	Period = 2,
	TotalTurnover = 3,
	ClosingBalance = 4
}
