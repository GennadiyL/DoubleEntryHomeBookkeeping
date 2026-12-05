using Reporting.Contracts.Services.Calculation;
using Reporting.Contracts.Services.Definition;
using Reporting.Contracts.Services.Preparation;
using Reporting.Contracts.Services.Reports;

namespace Reporting.Contracts.Services;

/// <summary>
/// Provides report definition conversion, preparation, calculation and CSV generation.
/// Business catalog services own persistence, ordering and group maintenance.
/// Conversion validates instructions without writing a report or tracking metadata.
/// Editor serialization cleans selections; Run serialization preserves selection intent.
/// Report identity remains outside the serialized definition.
/// Preparation and calculation use current data with UI interaction blocking.
/// Calculation returns a transient result reused by display and export.
/// No transaction spans this service and the separate Business catalog mutation.
/// </summary>
public interface IReportHandlingService
{
	/// <summary>
	/// Calculates the report independently from preparation using saved settings and entered dates.
	/// Returns transient results without modifying the saved definition.
	/// </summary>
	public Task<ReportCalculationInfo> Calculate(ReportRunInput command, CancellationToken cancellationToken = default);

	/// <summary>
	/// Resolves automatic dates and estimates report size before any date save or calculation.
	/// Returns the information needed for confirmation without persisting changes.
	/// </summary>
	public Task<ReportPreparationInfo> Prepare(ReportRunInput command, CancellationToken cancellationToken = default);

	/// <summary>
	/// Deserializes and validates saved instructions for the editor or Run workflow.
	/// Preserves missing selection identities and does not normalize or persist the definition.
	/// </summary>
	public Task<ReportDefinitionInfo> ConvertToDefinition(string json, CancellationToken cancellationToken = default);

	/// <summary>
	/// Validates and serializes instructions for a subsequent Business Add or Update.
	/// Editor saves pass cleanupSelections=true; Run date saves pass false to preserve overrides.
	/// Empty selections remain valid; cleanup removes missing identities and redundant overrides.
	/// Returns Json without writing the report or changing its catalog identity.
	/// </summary>
	public Task<string> ConvertFromDefinition(ReportDefinitionInfo definition, bool cleanupSelections, CancellationToken cancellationToken = default);

	/// <summary>
	/// Produces CSV content from an existing calculation without querying or recalculating data.
	/// Uses result precision and returns UTF-8 CSV with a BOM, positioned at the beginning.
	/// The caller saves the returned stream and owns its disposal.
	/// </summary>
	public Task<Stream> SaveCsv(ReportCalculationInfo calculation, CancellationToken cancellationToken = default);
}
