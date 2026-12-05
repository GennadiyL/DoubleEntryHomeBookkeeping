namespace Reporting.Contracts.Services.Definition;

/// <summary>
/// Contains presentation settings captured for a calculated report.
/// AmountPrecision controls monetary values in display and CSV export.
/// RatePrecision controls reference exchange rate formatting.
/// Both values use the dataset precision selected at calculation time.
/// Defaults match the standard amount and rate precision settings.
/// Export consumes this snapshot without reading current configuration.
/// These settings are separate from saved report filters and metadata.
/// This record contains no formatting behavior or persistent state.
/// </summary>
public record ReportSettingsInfo
{
	public int AmountPrecision { get; set; } = 2;
	public int RatePrecision { get; set; } = 4;
}
