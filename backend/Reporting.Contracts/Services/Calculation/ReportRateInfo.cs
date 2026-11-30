namespace Reporting.Contracts.Services.Calculation;

/// <summary>
/// Contains one reference exchange rate for a Balance report.
/// CurrencyId identifies a non-base currency column.
/// Rate expresses the conversion to the base currency.
/// The owning rate row supplies the valuation date.
/// The selected rate is the latest applicable rate on or before that date.
/// An initial rate supplies the agreed fallback when needed.
/// Turnover reports do not calculate or display these reference rates.
/// This result value is not a persistent rate catalog entry.
/// </summary>
public record ReportRateInfo
{
	public Guid CurrencyId { get; set; }
	public decimal Rate { get; set; }
}
