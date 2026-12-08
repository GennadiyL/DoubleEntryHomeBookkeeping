using Reporting.Contracts.Services.Definition;
using Reporting.Contracts.Services.Reports;

namespace Reporting.Contracts.Services.Calculation;

/// <summary>
/// Contains the complete transient result of a report calculation.
/// Name captures the saved report label for display and export, including empty results.
/// MetadataInfo records the effective settings and date boundaries used.
/// Currencies defines the common ordered columns for every result table.
/// Tables contains classification tables followed by the combined table.
/// Rates contains the optional Balance reference table after result tables.
/// Warnings remain separate from data rows and are not exported as data.
/// An empty Tables collection represents No matching data while metadata and columns remain.
/// SettingsInfo captures display and export settings without further database reads.
/// </summary>
public record ReportCalculationInfo
{
	public required string Name { get; set; }
	public required ReportMetadataInfo MetadataInfo { get; set; }
	public ReportSettingsInfo SettingsInfo { get; set; } = new();
	public List<ReportCurrencyInfo> Currencies { get; } = new();
	public List<ReportTableInfo> Tables { get; } = new();
	public List<ReportRateRowInfo> Rates { get; } = new();
	public List<string> Warnings { get; } = new();
}
