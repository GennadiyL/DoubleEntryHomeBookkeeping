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
/// Preparation delegates date resolution and size estimation; calculation remains separate.
/// Delegation preserves cancellation and operation exceptions.
/// </summary>
internal sealed class ReportHandlingService : IReportHandlingService
{
	private readonly IConvertToDefinitionOperation _convertToDefinition;
	private readonly IConvertFromDefinitionOperation _convertFromDefinition;
	private readonly IReportCsvOperation _csvOperation;
	private readonly IReportPrepareOperation _prepare;

	public ReportHandlingService(
		IConvertToDefinitionOperation convertToDefinition,
		IConvertFromDefinitionOperation convertFromDefinition,
		IReportCsvOperation csvOperation,
		IReportPrepareOperation prepare)
	{
		_convertToDefinition = convertToDefinition;
		_convertFromDefinition = convertFromDefinition;
		_csvOperation = csvOperation;
		_prepare = prepare;
	}

	public Task<string> ConvertFromDefinition(
		ReportDefinitionInfo definition,
		bool cleanupSelections,
		CancellationToken cancellationToken = default) =>
		_convertFromDefinition.ConvertFromDefinition(
			definition,
			cleanupSelections,
			cancellationToken);

	public Task<ReportDefinitionInfo> ConvertToDefinition(string json, CancellationToken cancellationToken = default) =>
		_convertToDefinition.ConvertToDefinition(json, cancellationToken);

	public Task<ReportPreparationInfo> Prepare(ReportRunInput command, CancellationToken cancellationToken = default) =>
		_prepare.Prepare(command, cancellationToken);

	public Task<ReportCalculationInfo> Calculate(ReportRunInput command, CancellationToken cancellationToken = default) =>
		throw new NotImplementedException();

	public Task<Stream> SaveCsv(ReportCalculationInfo calculation, CancellationToken cancellationToken = default) =>
		_csvOperation.SaveCsv(calculation, cancellationToken);
}
