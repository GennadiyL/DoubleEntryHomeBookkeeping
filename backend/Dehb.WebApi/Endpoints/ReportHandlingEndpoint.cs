using System.Text.Json;
using Reporting.Contracts.Services;
using Reporting.Contracts.Services.Calculation;
using Reporting.Contracts.Services.Definition;
using Reporting.Contracts.Services.Reports;

namespace Dehb.WebApi.Endpoints;

/// <summary>
/// Report Handling operations for the local Postman host.
/// </summary>
internal static class ReportHandlingEndpoint
{
	public static async Task<IResult> PrepareHandler(
		ReportRunInput command,
		IReportHandlingService service,
		CancellationToken cancellationToken = default) =>
		Results.Ok(await service.Prepare(command, cancellationToken));

	public static async Task<IResult> CalculateHandler(
		ReportRunInput command,
		IReportHandlingService service,
		CancellationToken cancellationToken = default) =>
		Results.Ok(await service.Calculate(command, cancellationToken));

	public static async Task<IResult> ConvertToDefinitionHandler(
		JsonElement json,
		IReportHandlingService service,
		CancellationToken cancellationToken = default) =>
		Results.Ok(await service.ConvertToDefinition(json.GetRawText(), cancellationToken));

	public static async Task<IResult> ConvertFromDefinitionHandler(
		ReportDefinitionInfo definition,
		bool cleanupSelections,
		IReportHandlingService service,
		CancellationToken cancellationToken = default) =>
		Results.Ok(await service.ConvertFromDefinition(
			definition,
			cleanupSelections,
			cancellationToken));

	public static async Task<IResult> SaveCsvHandler(
		ReportCalculationInfo calculation,
		IReportHandlingService service,
		CancellationToken cancellationToken = default) =>
		Results.Stream(
			await service.SaveCsv(calculation, cancellationToken),
			"text/csv",
			"report.csv");
}
