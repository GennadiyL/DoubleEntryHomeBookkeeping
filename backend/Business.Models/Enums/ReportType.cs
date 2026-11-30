namespace Business.Models.Enums;

/// <summary>
/// Selects the calculation represented by a saved report definition.
/// Turnover aggregates movements within each selected period.
/// Balance values holdings at each selected reporting date.
/// Undefined represents missing configuration and is rejected on save or run.
/// Numeric values are stored directly in report definition JSON.
/// Existing numeric assignments must remain stable across releases.
/// The type determines whether rates and supporting balance cells are applicable.
/// Calculation behavior belongs to the reporting service rather than this enum.
/// </summary>
public enum ReportType
{
	Undefined = 0,
	Turnover = 1,
	Balance = 2
}
