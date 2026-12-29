using Microsoft.AspNetCore.Mvc;
using Synchronization.Contracts.Services;
using Synchronization.Contracts.Services.Diagnostics;

namespace Dehb.WebApi.Endpoints;

/// <summary>
/// Diagnostics operations for the local Postman host.
/// </summary>
internal static class DiagnosticsEndpoint
{
	public static async Task<IResult> GetLatestSyncReportHandler([FromServices] IDiagnosticsService? service, CancellationToken cancellationToken = default)
	{
		if (service is null)
		{
			return Results.Problem(statusCode: StatusCodes.Status501NotImplemented, detail: "IDiagnosticsService is not implemented.");
		}
		return Results.Ok(await service.GetLatestSyncReport(cancellationToken));
	}

	public static async Task<IResult> CleanupLogsHandler([FromServices] IDiagnosticsService? service, CancellationToken cancellationToken = default)
	{
		if (service is null)
		{
			return Results.Problem(statusCode: StatusCodes.Status501NotImplemented, detail: "IDiagnosticsService is not implemented.");
		}
		return Results.Ok(await service.CleanupLogs(cancellationToken));
	}

	public static async Task<IResult> WriteDiagnosticHandler(
		WriteDiagnostic command,
		[FromServices] IDiagnosticsService? service,
		CancellationToken cancellationToken = default)
	{
		if (service is null)
		{
			return Results.Problem(statusCode: StatusCodes.Status501NotImplemented, detail: "IDiagnosticsService is not implemented.");
		}
		return Results.Ok(await service.WriteDiagnostic(command, cancellationToken));
	}
}
