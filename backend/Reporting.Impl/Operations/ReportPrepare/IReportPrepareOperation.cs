using Reporting.Contracts.Services.Preparation;
using Reporting.Contracts.Services.Reports;

namespace Reporting.Impl.Operations.ReportPrepare;

/// <summary>
/// Prepares effective report dates and the size confirmation decision.
/// Loads settings from an existing saved report.
/// Evaluates current classification selections without cleaning them.
/// Resolves automatic start dates from eligible transaction history.
/// Resolves an automatic end date to the current local day.
/// Uses the simple period estimate independently of empty-period hiding.
/// Returns no-data and warning information without calculating result tables.
/// Performs ordinary reads without saving dates or reserving a snapshot.
/// </summary>
internal interface IReportPrepareOperation
{
	public Task<ReportPreparationInfo> Prepare(ReportRunInput command, CancellationToken cancellationToken = default);
}
