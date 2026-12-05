using Reporting.Contracts.Services.Calculation;
using Reporting.Contracts.Services.Reports;

namespace Reporting.Impl.Operations.ReportCalculate;

/// <summary>
/// Calculates a saved report for independently supplied dates.
/// Reads current classifications and eligible accounting history.
/// Supports original-currency Turnover and dated Balance valuation.
/// Produces shared tables for UI and CSV without persistence.
/// Captures effective dates, currency order and precision settings.
/// Does not require a previous preparation call or confirmation token.
/// Caller UI prevents changes during the read workflow.
/// Cancellation and failures do not return partial results.
/// </summary>
internal interface IReportCalculateOperation
{
	Task<ReportCalculationInfo> Calculate(ReportRunInput command, CancellationToken cancellationToken = default);
}
