namespace Business.Models.Enums;

/// <summary>
/// Selects the calendar unit used to construct reporting periods.
/// Day represents daily reporting rather than an absent grouping option.
/// Weeks use the agreed Monday through Sunday calendar boundaries.
/// Months and years use calendar boundaries in the current device timezone.
/// The effective report range clips the first and last periods.
/// Undefined represents an unset value that save and run must reject.
/// Numeric assignments are persisted and must not be reordered.
/// Period generation and size estimation remain service responsibilities.
/// </summary>
public enum ReportPeriod
{
	Undefined = 0,
	Day = 1,
	Week = 2,
	Month = 3,
	Year = 4
}
