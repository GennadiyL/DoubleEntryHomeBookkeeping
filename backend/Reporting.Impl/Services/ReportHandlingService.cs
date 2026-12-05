using Reporting.Impl.Operations.ReportCalculate;
using DataAccess.Contracts;
using Reporting.Contracts.Services;
using Reporting.Contracts.Services.Calculation;
using Reporting.Contracts.Services.Definition;
using Reporting.Contracts.Services.Preparation;
using Reporting.Contracts.Services.Reports;
using Reporting.Impl.Operations.ConvertToDefinition;
using Reporting.Impl.Operations.ConvertFromDefinition;
using Reporting.Impl.Operations.ReportCsv;
using Reporting.Impl.Operations.ReportPrepare;
using Shared.Contracts;

namespace Reporting.Impl.Services;

/// <summary>
/// Exposes report handling through small delegating service methods.
/// Conversion to a definition is owned by its dedicated operation.
/// Conversion from a definition includes optional cleanup in its operation.
/// Both conversion paths share structural validation.
/// CSV formatting belongs to the export operation.
/// Catalog persistence remains outside this service.
/// Preparation and calculation each delegate to their own read-only operation.
/// Delegation preserves cancellation and operation exceptions.
/// </summary>
internal sealed class ReportHandlingService : IReportHandlingService
{
	private readonly IConvertToDefinitionOperation _convertToDefinitionOperation;
	private readonly IConvertFromDefinitionOperation _convertFromDefinitionOperation;
	private readonly IReportCsvOperation _csvOperation;
	private readonly IReportPrepareOperation _prepareOperation;
	private readonly IReportCalculateOperation _calculateOperation;

	public ReportHandlingService(
		IConvertToDefinitionOperation convertToDefinitionOperation,
		IConvertFromDefinitionOperation convertFromDefinitionOperation,
		IReportCsvOperation csvOperation,
		IReportPrepareOperation prepareOperation,
		IReportCalculateOperation calculateOperation)
	{
		_convertToDefinitionOperation = convertToDefinitionOperation;
		_convertFromDefinitionOperation = convertFromDefinitionOperation;
		_csvOperation = csvOperation;
		_prepareOperation = prepareOperation;
		_calculateOperation = calculateOperation;
	}

	public Task<string> ConvertFromDefinition(
		ReportDefinitionInfo definition,
		bool cleanupSelections,
		CancellationToken cancellationToken = default) =>
		_convertFromDefinitionOperation.ConvertFromDefinition(
			definition,
			cleanupSelections,
			cancellationToken);

	public Task<ReportDefinitionInfo> ConvertToDefinition(string json, CancellationToken cancellationToken = default) =>
		_convertToDefinitionOperation.ConvertToDefinition(json, cancellationToken);

	public Task<ReportPreparationInfo> Prepare(ReportRunInput command, CancellationToken cancellationToken = default) =>
		_prepareOperation.Prepare(command, cancellationToken);

	public Task<ReportCalculationInfo> Calculate(ReportRunInput command, CancellationToken cancellationToken = default) =>
		_calculateOperation.Calculate(command, cancellationToken);

	public Task<Stream> SaveCsv(ReportCalculationInfo calculation, CancellationToken cancellationToken = default) =>
		_csvOperation.SaveCsv(calculation, cancellationToken);
}
