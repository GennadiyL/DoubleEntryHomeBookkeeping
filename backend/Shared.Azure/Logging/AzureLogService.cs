using System.Diagnostics;
using System.Text;
using Microsoft.Extensions.Logging;
using Shared.Contracts;

namespace Shared.Azure.Logging;

/// <summary>
/// Routes shared diagnostics to the Azure host's logging providers.
/// One singleton observes the worker's current level filters for every call.
/// The caller supplies a safe technical message and compiler-generated source information.
/// Only the type name inferred from the source file, member and line are exported.
/// The active W3C activity supplies correlation across asynchronous calls.
/// Exception details contain types and stack frames without messages, data or file paths.
/// Providers own timestamps, severity, category, delivery and retention.
/// </summary>
internal sealed partial class AzureLogService : ILogService
{
	private readonly ILogger<AzureLogService> _logger;

	public AzureLogService(ILogger<AzureLogService> logger) => _logger = logger;

	public void CleanUp() { }

	public bool IsDebugEnabled => _logger.IsEnabled(LogLevel.Debug);
	public bool IsInfoEnabled => _logger.IsEnabled(LogLevel.Information);
	public bool IsWarnEnabled => _logger.IsEnabled(LogLevel.Warning);
	public bool IsErrorEnabled => _logger.IsEnabled(LogLevel.Error);
	public bool IsFatalEnabled => _logger.IsEnabled(LogLevel.Critical);

	void ILogService.Debug(
		string message,
		string filePath,
		int lineNumber,
		string memberName) => Write(
			LogLevel.Debug,
			message,
			null,
			filePath,
			lineNumber,
			memberName);

	void ILogService.Debug(
		string message,
		Exception exception,
		string filePath,
		int lineNumber,
		string memberName) => Write(
			LogLevel.Debug,
			message,
			exception,
			filePath,
			lineNumber,
			memberName);

	void ILogService.Debug(
		Exception exception,
		string filePath,
		int lineNumber,
		string memberName) => Write(
			LogLevel.Debug,
			null,
			exception,
			filePath,
			lineNumber,
			memberName);

	void ILogService.Info(
		string message,
		string filePath,
		int lineNumber,
		string memberName) => Write(
			LogLevel.Information,
			message,
			null,
			filePath,
			lineNumber,
			memberName);

	void ILogService.Info(
		string message,
		Exception exception,
		string filePath,
		int lineNumber,
		string memberName) => Write(
			LogLevel.Information,
			message,
			exception,
			filePath,
			lineNumber,
			memberName);

	void ILogService.Info(
		Exception exception,
		string filePath,
		int lineNumber,
		string memberName) => Write(
			LogLevel.Information,
			null,
			exception,
			filePath,
			lineNumber,
			memberName);

	void ILogService.Warn(
		string message,
		string filePath,
		int lineNumber,
		string memberName) => Write(
			LogLevel.Warning,
			message,
			null,
			filePath,
			lineNumber,
			memberName);

	void ILogService.Warn(
		string message,
		Exception exception,
		string filePath,
		int lineNumber,
		string memberName) => Write(
			LogLevel.Warning,
			message,
			exception,
			filePath,
			lineNumber,
			memberName);

	void ILogService.Warn(
		Exception exception,
		string filePath,
		int lineNumber,
		string memberName) => Write(
			LogLevel.Warning,
			null,
			exception,
			filePath,
			lineNumber,
			memberName);

	void ILogService.Error(
		string message,
		string filePath,
		int lineNumber,
		string memberName) => Write(
			LogLevel.Error,
			message,
			null,
			filePath,
			lineNumber,
			memberName);

	void ILogService.Error(
		string message,
		Exception exception,
		string filePath,
		int lineNumber,
		string memberName) => Write(
			LogLevel.Error,
			message,
			exception,
			filePath,
			lineNumber,
			memberName);

	void ILogService.Error(
		Exception exception,
		string filePath,
		int lineNumber,
		string memberName) => Write(
			LogLevel.Error,
			null,
			exception,
			filePath,
			lineNumber,
			memberName);

	void ILogService.Fatal(
		string message,
		string filePath,
		int lineNumber,
		string memberName) => Write(
			LogLevel.Critical,
			message,
			null,
			filePath,
			lineNumber,
			memberName);

	void ILogService.Fatal(
		string message,
		Exception exception,
		string filePath,
		int lineNumber,
		string memberName) => Write(
			LogLevel.Critical,
			message,
			exception,
			filePath,
			lineNumber,
			memberName);

	void ILogService.Fatal(
		Exception exception,
		string filePath,
		int lineNumber,
		string memberName) => Write(
			LogLevel.Critical,
			null,
			exception,
			filePath,
			lineNumber,
			memberName);

	private void Write(
		LogLevel level,
		string? message,
		Exception? exception,
		string filePath,
		int lineNumber,
		string memberName)
	{
		if (!_logger.IsEnabled(level))
		{
			return;
		}

		Activity? activity = Activity.Current;
		string eventType = level == LogLevel.Warning ? "Warning" : exception is null ? "Diagnostic" : "MethodException";
		string declaringType = SourceType(filePath);
		string? traceId = activity?.TraceId.ToString();
		string? spanId = activity?.SpanId.ToString();
		string? exceptionType = exception?.GetType().Name;
		string? stackTrace = exception is null ? null : SafeStackTrace(exception);
		LogEvent(
			level,
			eventType,
			message,
			declaringType,
			memberName,
			lineNumber,
			Environment.CurrentManagedThreadId,
			traceId,
			spanId,
			exceptionType,
			stackTrace);
	}

	private static string SourceType(string filePath)
	{
		string name = Path.GetFileNameWithoutExtension(filePath.Replace('\\', '/'));
		int suffix = name.IndexOf('.');
		return suffix < 0 ? name : name[..suffix];
	}

	private static string SafeStackTrace(Exception exception)
	{
		StringBuilder details = new();
		for (Exception? cause = exception; cause is not null; cause = cause.InnerException)
		{
			details.AppendLine(cause.GetType().FullName);
			details.Append(new StackTrace(cause, false));
		}
		return details.ToString();
	}

	[LoggerMessage(
		SkipEnabledCheck = true,
		Message = "{EventType} {DeclaringType}.{Method}:{LineNumber} {Message} {ExceptionType} {StackTrace} " +
			"ThreadId={ThreadId} TraceId={TraceId} SpanId={SpanId}")]
	private partial void LogEvent(
		LogLevel level,
		string eventType,
		string? message,
		string declaringType,
		string method,
		int lineNumber,
		int threadId,
		string? traceId,
		string? spanId,
		string? exceptionType,
		string? stackTrace);
}
