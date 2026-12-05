namespace DataAccess.Contracts.Dtos.Reporting;

/// <summary>
/// Carries eligible entry values in accounting order for reporting.
/// Produced by a server-side repository projection.
/// Avoids loading persistent entities and navigation graphs.
/// Account identities refer to the current dataset.
/// Monetary values remain in the account currency.
/// Calculation interprets the values under the saved report definition.
/// This detached record carries no persistence or calculation behavior.
/// Its lifetime is limited to the read-only report run.
/// </summary>
public record ReportEntryInfo
{
	public Guid AccountId { get; set; }
	public DateTime DateTime { get; set; }
	public decimal Amount { get; set; }
	public decimal Rate { get; set; }
	public decimal CumulativeAmount { get; set; }
}
