using DataAccess.Contracts;
using Reporting.Contracts.Services;
using Reporting.Contracts.Services.Calculation;
using Reporting.Contracts.Services.Definition;
using Reporting.Contracts.Services.Preparation;
using Reporting.Contracts.Services.Reports;
using Reporting.Impl.Operations.ConvertToDefinition;
using Reporting.Impl.Operations.ConvertFromDefinition;
using Reporting.Impl.Operations.ReportCsv;
using Shared.Contracts;

namespace Reporting.Impl.Services;

/// <summary>
/// Exposes report handling through small delegating service methods.
/// Conversion to a definition is owned by its dedicated operation.
/// Conversion from a definition includes optional cleanup in its operation.
/// Both conversion paths share structural validation.
/// CSV formatting belongs to the export operation.
/// Catalog persistence remains outside this service.
/// Preparation and calculation await separate implementation steps.
/// Delegation preserves cancellation and operation exceptions.
/// </summary>
internal sealed class ReportHandlingService : IReportHandlingService
{
	private readonly IConvertToDefinitionOperation _convertToDefinition;
	private readonly IConvertFromDefinitionOperation _convertFromDefinition;
	private readonly IReportCsvOperation _csvOperation;

	public ReportHandlingService(
		IConvertToDefinitionOperation convertToDefinition,
		IConvertFromDefinitionOperation convertFromDefinition,
		IReportCsvOperation csvOperation)
	{
		_convertToDefinition = convertToDefinition;
		_convertFromDefinition = convertFromDefinition;
		_csvOperation = csvOperation;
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
		throw new NotImplementedException();

	public Task<ReportCalculationInfo> Calculate(ReportRunInput command, CancellationToken cancellationToken = default) =>
		throw new NotImplementedException();

	public Task<Stream> SaveCsv(ReportCalculationInfo calculation, CancellationToken cancellationToken = default) =>
		_csvOperation.SaveCsv(calculation, cancellationToken);
}
