using System.Diagnostics;
using System.Globalization;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Primitives;
using NLog;
using NLog.Config;
using Shared.Contracts;

namespace Shared.NLog.Logging;

/// <summary>
/// Writes application diagnostics through a private NLog factory owned by the host.
/// A single instance handles all scopes and observes configuration reloads.
/// Enabled flags account for every category because the shared flags have no caller context.
/// Each write checks the caller's own threshold before preparing structured fields.
/// Caller metadata and the active W3C activity identify the operation across hosts.
/// Callers supply safe messages. Exception messages, data and file paths are excluded.
/// Disposing the host releases the configuration subscription and file target.
/// </summary>
internal sealed class NLogService : ILogService, IDisposable
{
	private readonly LogFactory _factory = new() { AutoShutdown = false };
	private readonly IDateTimeService _dateTimeService;
	private readonly LogFiles _files;
	private readonly IDisposable _reload;
	private readonly Logger _logger;
	private volatile Dictionary<string, LogLevel> _levels;

	public NLogService(
		IConfiguration configuration,
		IDateTimeService dateTimeService,
		LogFiles files)
	{
		_dateTimeService = dateTimeService;
		_files = files;
		LoggingConfiguration logging = new(_factory);
		logging.AddRuleForAllLevels(_files.CreateTarget());
		_factory.Configuration = logging;
		_logger = _factory.GetLogger(nameof(NLogService));
		_levels = ReadLevels(configuration);
		_reload = ChangeToken.OnChange(configuration.GetReloadToken, () => _levels = ReadLevels(configuration));
	}

	public bool IsDebugEnabled => IsEnabled(LogLevel.Debug);
	public bool IsInfoEnabled => IsEnabled(LogLevel.Info);
	public bool IsWarnEnabled => IsEnabled(LogLevel.Warn);
	public bool IsErrorEnabled => IsEnabled(LogLevel.Error);
	public bool IsFatalEnabled => IsEnabled(LogLevel.Fatal);

	public void CleanUp() => _files.CleanUp(DateOnly.FromDateTime(_dateTimeService.Today));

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
			LogLevel.Info,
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
			LogLevel.Info,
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
			LogLevel.Info,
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
			LogLevel.Warn,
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
			LogLevel.Warn,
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
			LogLevel.Warn,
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
			LogLevel.Fatal,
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
			LogLevel.Fatal,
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
			LogLevel.Fatal,
			null,
			exception,
			filePath,
			lineNumber,
			memberName);

	private static Dictionary<string, LogLevel> ReadLevels(IConfiguration configuration)
	{
		Dictionary<string, LogLevel> levels = new(StringComparer.OrdinalIgnoreCase) { ["Default"] = LogLevel.Warn };
		foreach (IConfigurationSection setting in configuration.GetSection("NLog:LogLevel").GetChildren())
		{
			LogLevel? level = LogLevel.AllLevels.FirstOrDefault(item =>
				item.Name.Equals(setting.Value, StringComparison.OrdinalIgnoreCase));
			if (level is not null)
			{
				levels[setting.Key] = level;
			}
		}
		return levels;
	}

	private bool IsEnabled(LogLevel level) => _levels.Values.Any(minimum => level >= minimum);

	private void Write(
		LogLevel level,
		string? message,
		Exception? exception,
		string filePath,
		int lineNumber,
		string memberName)
	{
		Dictionary<string, LogLevel> levels = _levels;
		string path = filePath.Replace('\\', '/');
		string type = Path.GetFileNameWithoutExtension(path).Split('.')[0];
		string category = Category(path, type);
		if (level < levels.GetValueOrDefault(category, levels["Default"]))
		{
			return;
		}

		DateTimeOffset now = new(_dateTimeService.Now);
		LogEventInfo entry = new() { Level = level, TimeStamp = now.DateTime };
		entry.Properties["Timestamp"] = now.ToString("O", CultureInfo.InvariantCulture);
		entry.Properties["Level"] = level.Name;
		entry.Properties["Category"] = category;
		entry.Properties["EventType"] = level == LogLevel.Warn ? "Warning" : exception is null ? "Diagnostic" : "MethodException";
		entry.Properties["DeclaringType"] = type;
		entry.Properties["Method"] = memberName;
		entry.Properties["LineNumber"] = lineNumber;
		entry.Properties["ThreadId"] = Environment.CurrentManagedThreadId;
		entry.Properties["Message"] = message;
		AddContext(entry, exception);
		_logger.Log(entry);
	}

	private static string Category(string path, string type)
	{
		const string marker = "/backend/";
		int index = path.LastIndexOf(marker, StringComparison.OrdinalIgnoreCase);
		if (index < 0)
		{
			return type;
		}

		string project = path[(index + marker.Length)..].Split('/')[0];
		return project.EndsWith(".Impl", StringComparison.Ordinal) ? project[..^5] : project;
	}

	private static void AddContext(LogEventInfo entry, Exception? exception)
	{
		Activity? activity = Activity.Current;
		entry.Properties["TraceId"] = activity?.TraceId.ToString();
		entry.Properties["SpanId"] = activity?.SpanId.ToString();
		if (exception is null)
		{
			return;
		}

		StringBuilder details = new();
		for (Exception? cause = exception; cause is not null; cause = cause.InnerException)
		{
			details.AppendLine(cause.GetType().FullName);
			details.Append(new StackTrace(cause, false));
		}
		entry.Properties["ExceptionType"] = exception.GetType().Name;
		entry.Properties["StackTrace"] = details.ToString();
	}

	public void Dispose()
	{
		_reload.Dispose();
		_factory.Dispose();
	}
}
