using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using Shared.Contracts;

namespace Dehb.WebApi;

/// <summary>
/// Records the lifetime of a local HTTP request around the exception handler.
/// The selected handler's metadata supplies a stable operation name.
/// The host request identifier correlates entry, error and exit across middleware.
/// The exception handler records mapped failures before returning the final status.
/// Failures that escape the pipeline retain their original stack.
/// Request bodies, headers, paths and query values are excluded.
/// </summary>
internal sealed class RequestLoggingMiddleware
{
	private readonly RequestDelegate _next;
	private readonly ILogService _log;

	public RequestLoggingMiddleware(RequestDelegate next, ILogService log)
	{
		_next = next;
		_log = log;
	}

	public async Task InvokeAsync(HttpContext context)
	{
		if (!_log.IsWarnEnabled && !_log.IsErrorEnabled)
		{
			await _next(context);
			return;
		}
		string operation = Operation(context.GetEndpoint());
		string requestId = context.TraceIdentifier;
		long started = Stopwatch.GetTimestamp();
		if (_log.IsWarnEnabled)
		{
			_log.Warn($"On Enter {operation}. Request {requestId}.");
		}

		string? outcome = null;
		try
		{
			await _next(context);
		}
		catch (Exception error) when (error is not OperationCanceledException || !context.RequestAborted.IsCancellationRequested)
		{
			outcome = "Failed";
			if (_log.IsErrorEnabled)
			{
				_log.Error($"On Error {operation}. Request {requestId}.", error);
			}
			throw;
		}
		finally
		{
			if (_log.IsWarnEnabled)
			{
				outcome ??= context.RequestAborted.IsCancellationRequested
					? "Cancelled"
					: $"HTTP {context.Response.StatusCode}";
				string elapsed = Stopwatch.GetElapsedTime(started).TotalMilliseconds.ToString("F3", CultureInfo.InvariantCulture);
				_log.Warn($"On Exit {operation}. Request {requestId}. {outcome}. ElapsedMs={elapsed}");
			}
		}
	}

	internal static string Operation(Endpoint? endpoint)
	{
		MethodInfo? method = endpoint?.Metadata.GetMetadata<MethodInfo>();
		return method?.DeclaringType is Type type ? $"{type.Name}.{method.Name}" : "Request";
	}
}
