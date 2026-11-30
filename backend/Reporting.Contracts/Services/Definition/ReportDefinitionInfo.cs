using Business.Models.Entities.Reporting;

namespace Reporting.Contracts.Services.Definition;

/// <summary>
/// Contains the calculation instructions stored in a report's JSON field.
/// The report identity, name and catalog membership are stored separately.
/// Each classification filter combines explicit and inherited selection rules.
/// Nullable dates are resolved for each run without replacing saved null values.
/// Type, Grouping and Period are validated before saving or running.
/// HideEmptyPeriods is retained but ignored for Balance reports.
/// Creation defaults and current-month dates are supplied by the caller.
/// This record contains neither calculated results nor serialization behavior.
/// </summary>
public record ReportDefinitionInfo
{
	public required ReportMetadataInfo MetadataInfo { get; set; }
	public required ReportSelectionInfo Category { get; set; }
	public required ReportSelectionInfo Correspondent { get; set; }
	public required ReportSelectionInfo Project { get; set; }
}



