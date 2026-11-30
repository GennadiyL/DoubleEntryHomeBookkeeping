namespace Reporting.Contracts.Services.Calculation;

/// <summary>
/// Identifies the semantic role of a calculated report table.
/// Undefined represents an unset value.
/// Classification represents one classification element or Unassigned.
/// Combined represents the summary across classification tables.
/// The kind distinguishes null classification identities.
/// It does not select the report classification dimension.
/// The result orders classification tables before the combined table.
/// Explicit values remain stable for numeric serialization.
/// </summary>
public enum ReportTableType
{
	Undefined = 0,
	Classification = 1,
	Combined = 2
}
