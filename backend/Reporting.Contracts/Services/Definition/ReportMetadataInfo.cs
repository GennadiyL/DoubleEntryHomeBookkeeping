using Business.Models.Enums;

namespace Reporting.Contracts.Services.Definition;

/// <summary>
/// Contains report settings shared by definitions and result headers.
/// Type, Grouping and Period select the calculation and calendar layout.
/// Saved From and To may be null to request automatic date resolution.
/// Result To is resolved; result From may be absent when no history matches.
/// HideEmptyPeriods is retained for either report type.
/// Balance calculation and display ignore HideEmptyPeriods.
/// Report identity and catalog fields remain outside the Json definition.
/// Calculation returns effective values without replacing saved automatic dates.
/// </summary>
public record ReportMetadataInfo
{
	public ReportType Type { get; set; }
	public ReportGrouping Grouping { get; set; }
	public ReportPeriod Period { get; set; }
	public DateOnly? From { get; set; }
	public DateOnly? To { get; set; }
	public bool? HideEmptyPeriods { get; set; }
}
