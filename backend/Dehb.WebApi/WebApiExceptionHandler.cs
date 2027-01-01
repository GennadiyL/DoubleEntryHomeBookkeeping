using Business.Models.Exceptions;
using Exchange.Models.Setups;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Reporting.Contracts.Exceptions;
using Shared.Contracts;

namespace Dehb.WebApi;

/// <summary>
/// Defines the Web API exception handler.
/// Logs unhandled exceptions and converts known business failures into HTTP problem details.
/// ASP.NET Core resolves the handler from dependency injection during exception processing.
/// It recognizes business exceptions without exposing concrete business implementations.
/// It does not throw business exceptions or implement service validation.
/// </summary>
internal class WebApiExceptionHandler : IExceptionHandler
{
	private readonly ILogService _logService;

	public WebApiExceptionHandler(ILogService logService) => _logService = logService;

	public async ValueTask<bool> TryHandleAsync(
		HttpContext httpContext,
		Exception exception,
		CancellationToken cancellationToken = default)
	{
		int statusCode = exception switch
		{
			BadHttpRequestException badRequest => badRequest.StatusCode,
			MasterOperationException { Failure: MasterFailure.MasterDeleted or MasterFailure.MasterUnavailable or
				MasterFailure.RegistrationRemoved } => StatusCodes.Status404NotFound,
			MasterOperationException or MasterBusyException or IncompatibleSchemaException => StatusCodes.Status409Conflict,
			InvalidReportDefinitionException or InvalidSyncBatchException => StatusCodes.Status400BadRequest,
			ArgumentException or InvalidDataException => StatusCodes.Status400BadRequest,
			FileNotFoundException => StatusCodes.Status404NotFound,
			GroupNotFoundException => StatusCodes.Status404NotFound,
			ElementNotFoundException => StatusCodes.Status404NotFound,
			CurrencyNotFoundException => StatusCodes.Status404NotFound,
			InvalidCurrencyException => StatusCodes.Status400BadRequest,
			InvalidCurrencyCodeException => StatusCodes.Status400BadRequest,
			InvalidGroupException => StatusCodes.Status400BadRequest,
			InvalidElementException => StatusCodes.Status400BadRequest,

			_ => StatusCodes.Status500InternalServerError
		};

		if (_logService.IsErrorEnabled)
		{
			Endpoint? endpoint = httpContext.Features.Get<IExceptionHandlerFeature>()?.Endpoint;
			string operation = RequestLoggingMiddleware.Operation(endpoint);
			_logService.Error($"On Error {operation}. Request {httpContext.TraceIdentifier}. HTTP {statusCode}.", exception);
		}
		httpContext.Response.StatusCode = statusCode;
		ProblemDetails problem = new()
		{
			Status = statusCode,
			Title = statusCode == StatusCodes.Status500InternalServerError
				? "An unexpected error occurred."
				: exception.Message
		};
		if (exception is MasterOperationException master)
		{
			problem.Extensions["failure"] = master.Failure.ToString();
		}
		await httpContext.Response.WriteAsJsonAsync(problem, cancellationToken);

		return true;
	}
}
