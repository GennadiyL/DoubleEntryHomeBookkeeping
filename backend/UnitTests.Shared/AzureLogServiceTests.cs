using System.Diagnostics;
using Microsoft.Extensions.Logging;
using NSubstitute;
using NUnit.Framework;
using Shared.Azure.Logging;
using Shared.Contracts;

namespace UnitTests.Shared;

/// <summary>
/// Exercises the Azure adapter through the same shared contract used by production callers.
/// A local logger captures the state and exception passed to the worker provider.
/// All overloads must preserve severity and follow runtime changes to logging filters.
/// The activity is created locally to check W3C correlation without an Azure connection.
/// Failure tests check both rendered messages and structured values for sensitive data.
/// The tests leave transport and retention to the configured host providers.
/// </summary>
[TestFixture(Category = "Local")]
internal sealed class AzureLogServiceTests
{
	private ILogger _logger = null!;
	private ILogService _log = null!;

	[SetUp]
	public void SetUp()
	{
		_logger = Substitute.For<ILogger>();
		_logger.IsEnabled(Arg.Any<LogLevel>()).Returns(true);
		ILoggerFactory factory = Substitute.For<ILoggerFactory>();
		factory.CreateLogger(Arg.Any<string>()).Returns(_logger);
		_log = new AzureLogService(factory.CreateLogger<AzureLogService>());
	}

	[Test]
	public void EveryOverloadPreservesSeverity()
	{
		Exception error = new InvalidOperationException();
		_log.Debug("Debug");
		_log.Debug("Debug", error);
		_log.Debug(error);
		_log.Info("Info");
		_log.Info("Info", error);
		_log.Info(error);
		_log.Warn("Warn");
		_log.Warn("Warn", error);
		_log.Warn(error);
		_log.Error("Error");
		_log.Error("Error", error);
		_log.Error(error);
		_log.Fatal("Fatal");
		_log.Fatal("Fatal", error);
		_log.Fatal(error);

		LogLevel[] levels = [LogLevel.Debug, LogLevel.Information, LogLevel.Warning, LogLevel.Error, LogLevel.Critical];
		Assert.That(Events().Select(args => args[0]), Is.EqualTo(levels.SelectMany(level => Enumerable.Repeat(level, 3))));
	}

	[Test]
	public void EnabledFlagsAndWritesObserveChangesToProviderFilters()
	{
		_logger.IsEnabled(Arg.Any<LogLevel>()).Returns(call => call.Arg<LogLevel>() >= LogLevel.Warning);
		Assert.That(_log.IsDebugEnabled, Is.False);
		Assert.That(_log.IsInfoEnabled, Is.False);
		Assert.That(_log.IsWarnEnabled, Is.True);
		Assert.That(_log.IsErrorEnabled, Is.True);
		Assert.That(_log.IsFatalEnabled, Is.True);
		_log.Debug("Skipped");
		_log.Info(new IOException());
		Assert.That(Events(), Is.Empty);

		_logger.IsEnabled(LogLevel.Information).Returns(true);
		Assert.That(_log.IsInfoEnabled, Is.True);
		_log.Info("Now visible");
		Assert.That(Fields()["EventType"], Is.EqualTo("Diagnostic"));
	}

	[Test]
	public void WarningIncludesCallerAndActiveTrace()
	{
		using Activity activity = new Activity("Test").SetIdFormat(ActivityIdFormat.W3C).Start();
		_log.Warn("Lease lost.", new IOException());
		Dictionary<string, object?> fields = Fields();
		Assert.That(fields["EventType"], Is.EqualTo("Warning"));
		Assert.That(fields["Message"], Is.EqualTo("Lease lost."));
		Assert.That(fields["DeclaringType"], Is.EqualTo(nameof(AzureLogServiceTests)));
		Assert.That(fields["Method"], Is.EqualTo(nameof(WarningIncludesCallerAndActiveTrace)));
		Assert.That(fields["LineNumber"], Is.GreaterThan(0));
		Assert.That(fields["ThreadId"], Is.EqualTo(Environment.CurrentManagedThreadId));
		Assert.That(fields["TraceId"], Is.EqualTo(activity.TraceId.ToString()));
		Assert.That(fields["SpanId"], Is.EqualTo(activity.SpanId.ToString()));
	}

	[Test]
	public void ErrorOmitsExceptionMessagesDataAndSourceDirectories()
	{
		Exception error = new InvalidOperationException("private outer", new IOException("private inner"));
		error.Data["key"] = "private data";
		try
		{
			throw error;
		}
		catch (InvalidOperationException failure)
		{
			_log.Error(
				"Operation failed.",
				failure,
				@"C:\private\Worker.Http.cs");
		}

		object?[] arguments = Events().Single();
		Assert.That(arguments[3], Is.Null);
		Assert.That(arguments[2]!.ToString(), Does.Not.Contain("private"));
		Dictionary<string, object?> fields = Fields();
		Assert.That(fields["EventType"], Is.EqualTo("MethodException"));
		Assert.That(fields["DeclaringType"], Is.EqualTo("Worker"));
		Assert.That(fields["ExceptionType"], Is.EqualTo(nameof(InvalidOperationException)));
		Assert.That(fields["StackTrace"], Does.Contain(nameof(ErrorOmitsExceptionMessagesDataAndSourceDirectories)));
		Assert.That(fields["StackTrace"], Does.Contain(nameof(IOException)));
		Assert.That(fields["StackTrace"], Does.Not.Contain(".cs"));
		Assert.That(string.Join(" ", fields.Values), Does.Not.Contain("private"));
	}

	private IEnumerable<object?[]> Events() => _logger.ReceivedCalls()
		.Where(call => call.GetMethodInfo().Name == nameof(ILogger.Log))
		.Select(call => call.GetArguments());

	private Dictionary<string, object?> Fields() =>
		((IEnumerable<KeyValuePair<string, object?>>)Events().Single()[2]!).ToDictionary();
}
