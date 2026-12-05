using Reporting.Contracts.Services.Calculation;

namespace Reporting.Impl.Operations.ReportCsv;

/// <summary>
/// Exports an existing report result to a caller-owned CSV stream.
/// Uses the effective metadata and captured numeric precision.
/// Retains the result table, row and currency order.
/// Does not query data, calculate totals or reinterpret filters.
/// Encodes invariant values and escaped text as UTF-8 with a BOM.
/// Supporting labels and headers remain English.
/// Returns the completed stream positioned at its beginning.
/// File selection, naming and saving belong to the caller.
/// </summary>
internal interface IReportCsvOperation
{
	public Task<Stream> SaveCsv(ReportCalculationInfo calculation, CancellationToken cancellationToken = default);
}
