namespace Reporting.Contracts.Services.Reports;

/// <summary>
/// Supplies the saved report identity and entered dates for preparation or calculation.
/// Both operations read non-date settings from the saved definition.
/// Null From resolves from matching transaction history.
/// Null To resolves to the current device-local date.
/// Prepare estimates report size without changing the saved report.
/// Calculate remains independently callable and does not save dates.
/// After confirmation, the UI persists changed entered dates through Business Update.
/// Unchanged dates skip conversion and Update; resolved dates do not replace null intent.
/// </summary>
public record ReportRunInput
{
	public Guid ReportId { get; set; }
	public DateOnly? From { get; set; }
	public DateOnly? To { get; set; }
}
