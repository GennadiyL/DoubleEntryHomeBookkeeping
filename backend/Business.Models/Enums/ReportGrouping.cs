namespace Business.Models.Enums;

/// <summary>
/// Selects the account classification used to partition report tables.
/// Each matching classification element produces its own table.
/// Unassigned accounts form a separate table when selected and applicable.
/// Classification groups affect selection rather than adding result subtotals.
/// Undefined represents missing configuration and is not a valid grouping.
/// Numeric assignments are persisted in report definition JSON.
/// The current account classifications determine historical report attribution.
/// This enum is independent of the calendar period selected for result rows.
/// </summary>
public enum ReportGrouping
{
	Undefined = 0,
	Category = 1,
	Correspondent = 2,
	Project = 3
}
