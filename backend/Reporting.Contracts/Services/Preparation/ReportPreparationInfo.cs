namespace Reporting.Contracts.Services.Preparation;

/// <summary>
/// Contains resolved dates and the report size estimate.
/// EffectiveFrom is absent when matching history cannot resolve it.
/// EffectiveTo contains the resolved inclusive end date.
/// EstimatedPeriods uses the configured simple period estimate.
/// RequiresConfirmation indicates that the size threshold is exceeded.
/// NoMatchingData identifies a run with no eligible data.
/// An empty outcome has a zero estimate and requires no confirmation.
/// Warnings are separate from the calculated report result.
/// </summary>
public record ReportPreparationInfo
{
	public DateOnly? EffectiveFrom { get; set; }
	public DateOnly EffectiveTo { get; set; }
	public decimal EstimatedPeriods { get; set; }
	public bool RequiresConfirmation { get; set; }
	public bool NoMatchingData { get; set; }
	public List<string> Warnings { get; } = new();
}
