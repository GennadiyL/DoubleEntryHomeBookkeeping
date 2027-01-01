using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NSubstitute;
using NUnit.Framework;
using Shared.Contracts;
using Shared.Impl;
using Shared.NLog;

namespace UnitTests.Shared;

/// <summary>
/// Exercises the local logger through the production Shared service registrations.
/// Each test owns a directory, service provider and independently adjustable clock.
/// A controlled local time crosses midnight to verify file rotation and the device offset.
/// The tests read the actual UTF-8 output while the host is running.
/// They cover filtering, correlation, exception handling and calendar retention.
/// No other host or global NLog configuration is needed.
/// </summary>
[TestFixture(Category = "Local")]
internal sealed class NLogServiceTests
{
	private DirectoryInfo _root = null!;
	private ServiceProvider _provider = null!;
	private DateTime _now;
	private IDateTimeService _dateTimeService = null!;
	private IConfigurationRoot _configuration = null!;
	private ILogService Log => _provider.GetRequiredService<ILogService>();
	private string Today => Path.Combine(_root.FullName, "2026-12-31.log");

	[SetUp]
	public void SetUp()
	{
		_root = Directory.CreateTempSubdirectory("dehb-logs-");
		_now = new DateTime(
			2026,
			12,
			31,
			23,
			59,
			0,
			DateTimeKind.Local);
		_dateTimeService = Substitute.For<IDateTimeService>();
		_dateTimeService.Now.Returns(_ => _now);
		_dateTimeService.Today.Returns(_ => _now.Date);
		_configuration = new ConfigurationBuilder().AddInMemoryCollection().Build();
		_configuration["NLog:Directory"] = _root.FullName;
		ServiceCollection services = new();
		services.AddSingleton<IConfiguration>(_ => _configuration);
		services.AddSharedModule();
		services.Replace(ServiceDescriptor.Singleton(_dateTimeService));
		services.AddNLogModule();
		_provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
	}

	[TearDown]
	public void TearDown()
	{
		_provider.Dispose();
		_root.Delete(true);
	}

	[Test]
	public void SharedLoggerWritesOneUtf8LineWithCallerAndTrace()
	{
		using IServiceScope scope = _provider.CreateScope();
		Assert.That(scope.ServiceProvider.GetRequiredService<ISharedContext>().LogService, Is.SameAs(Log));
		Assert.That(_provider.GetServices<ILogService>().Single(), Is.SameAs(Log));
		using Activity activity = new Activity("Test").SetIdFormat(ActivityIdFormat.W3C).Start();
		const string message = "Warning \"one\"\nРядок два";
		Log.Warn(message);
		string line = File.ReadAllLines(Today, new UTF8Encoding(false, true)).Single();
		using JsonDocument document = JsonDocument.Parse(line);
		JsonElement entry = document.RootElement;
		Assert.That(entry.GetProperty("Message").GetString(), Is.EqualTo(message));
		Assert.That(entry.GetProperty("Timestamp").GetString(), Is.EqualTo(_now.ToString("O", CultureInfo.InvariantCulture)));
		Assert.That(entry.GetProperty("EventType").GetString(), Is.EqualTo("Warning"));
		Assert.That(entry.GetProperty("DeclaringType").GetString(), Is.EqualTo(nameof(NLogServiceTests)));
		Assert.That(entry.GetProperty("Method").GetString(), Is.EqualTo(nameof(SharedLoggerWritesOneUtf8LineWithCallerAndTrace)));
		Assert.That(entry.GetProperty("LineNumber").GetInt32(), Is.GreaterThan(0));
		Assert.That(entry.GetProperty("ThreadId").GetInt32(), Is.EqualTo(Environment.CurrentManagedThreadId));
		Assert.That(entry.GetProperty("TraceId").GetString(), Is.EqualTo(activity.TraceId.ToString()));
		Assert.That(entry.GetProperty("SpanId").GetString(), Is.EqualTo(activity.SpanId.ToString()));
	}

	[Test]
	public void NestedExceptionsExcludeMessagesDataAndSourceDirectories()
	{
		Exception error = new InvalidOperationException("private outer", new IOException("private inner"));
		error.Data["key"] = "private data";
		try
		{
			throw error;
		}
		catch (InvalidOperationException failure)
		{
			Log.Error(
				"Operation failed.",
				failure,
				@"C:\private\backend\Synchronization.Impl\Services\Process.Part.cs",
				32,
				"Run");
		}
		string line = File.ReadLines(Today).Single();
		Assert.That(line, Does.Not.Contain("private"));
		using JsonDocument document = JsonDocument.Parse(line);
		JsonElement entry = document.RootElement;
		Assert.That(entry.GetProperty("Category").GetString(), Is.EqualTo("Synchronization"));
		Assert.That(entry.GetProperty("DeclaringType").GetString(), Is.EqualTo("Process"));
		Assert.That(entry.GetProperty("EventType").GetString(), Is.EqualTo("MethodException"));
		Assert.That(entry.GetProperty("ExceptionType").GetString(), Is.EqualTo(nameof(InvalidOperationException)));
		string? stackTrace = entry.GetProperty("StackTrace").GetString();
		Assert.That(stackTrace, Does.Contain(nameof(IOException)).And.Contain(nameof(NestedExceptionsExcludeMessagesDataAndSourceDirectories)));
	}

	[Test]
	public void ReloadChangesCategoryAndDefaultLevelsWithoutReplacingLogger()
	{
		ILogService log = Log;
		Assert.That(log.IsDebugEnabled || log.IsInfoEnabled, Is.False);
		Assert.That(log.IsWarnEnabled && log.IsErrorEnabled && log.IsFatalEnabled, Is.True);
		log.Info("Filtered");
		Assert.That(File.Exists(Today), Is.False);
		_configuration["NLog:LogLevel:Synchronization"] = "Info";
		_configuration["NLog:LogLevel:Default"] = "Error";
		_configuration.Reload();
		Assert.That(log.IsInfoEnabled, Is.True);
		log.Info("Enabled", "/repo/backend/Synchronization.Impl/Service.cs");
		log.Warn("Filtered", "/repo/backend/Master.Impl/Service.cs");
		Assert.That(File.ReadLines(Today).Single(), Does.Contain("Enabled"));
		_configuration["NLog:LogLevel:Synchronization"] = "Off";
		_configuration.Reload();
		Assert.That(log.IsWarnEnabled, Is.False);
		log.Fatal("Filtered", "/repo/backend/Synchronization.Impl/Service.cs");
		Assert.That(File.ReadLines(Today).Count(), Is.EqualTo(1));
	}

	[Test]
	public void EveryOverloadPreservesSeverity()
	{
		_configuration["NLog:LogLevel:Default"] = "Debug";
		Exception error = new IOException();
		Log.Debug("Debug");
		Log.Debug("Debug", error);
		Log.Debug(error);
		Log.Info("Info");
		Log.Info("Info", error);
		Log.Info(error);
		Log.Warn("Warn");
		Log.Warn("Warn", error);
		Log.Warn(error);
		Log.Error("Error");
		Log.Error("Error", error);
		Log.Error(error);
		Log.Fatal("Fatal");
		Log.Fatal("Fatal", error);
		Log.Fatal(error);
		string[] levels = ["Debug", "Info", "Warn", "Error", "Fatal"];
		IEnumerable<string?> actual = File.ReadLines(Today)
			.Select(line => JsonSerializer.Deserialize<JsonElement>(line).GetProperty("Level").GetString());
		Assert.That(actual, Is.EqualTo(levels.SelectMany(level => Enumerable.Repeat(level, 3))));
	}

	[Test]
	public void OnlyExplicitCleanupCallsTheInjectedFileServices()
	{
		IDirectoryService directories = Substitute.For<IDirectoryService>();
		IFileService files = Substitute.For<IFileService>();
		string expired = Path.Combine(_root.FullName, "2026-12-24.log");
		string oldest = Path.Combine(_root.FullName, "2026-12-25.log");
		directories.EnumerateFiles(_root.FullName, "????-??-??.log").Returns([expired, oldest]);
		ServiceCollection services = new();
		services.AddSingleton(_provider.GetRequiredService<IConfiguration>());
		services.AddSingleton(_dateTimeService);
		services.AddSingleton(directories);
		services.AddSingleton(files);
		services.AddNLogModule();
		using ServiceProvider provider = services.BuildServiceProvider();
		ILogService log = provider.GetRequiredService<ILogService>();
		Assert.That(directories.ReceivedCalls(), Is.Empty);
		log.CleanUp();
		directories.Received(1).CreateDirectory(_root.FullName);
		files.Received(1).Delete(expired);
		_now = _now.AddDays(8);
		_configuration.Reload();
		directories.Received(1).EnumerateFiles(_root.FullName, "????-??-??.log");
		files.DidNotReceive().Delete(oldest);
	}

	[Test]
	public void UnavailableDirectoryDoesNotInterruptStartupAndCleanupWaitsForAnotherCall()
	{
		string path = Path.Combine(_root.FullName, "Diagnostics");
		File.WriteAllText(path, "occupied");
		_configuration["NLog:Directory"] = path;
		Assert.DoesNotThrow(Log.CleanUp);
		Assert.DoesNotThrow(() => Log.Warn("Directory unavailable"));
		Assert.That(File.ReadAllText(path), Is.EqualTo("occupied"));
		File.Delete(path);
		Directory.CreateDirectory(path);
		string expired = Path.Combine(path, "2026-01-01.log");
		File.WriteAllText(expired, "old");
		_now = _now.AddMinutes(1);
		Assert.That(File.Exists(expired), Is.True);
		Log.CleanUp();
		Assert.That(File.Exists(expired), Is.False);
		Log.Warn("Recovered");
		string current = Path.Combine(path, "2027-01-01.log");
		Assert.That(File.ReadLines(current).Single(), Does.Contain("Recovered"));
	}

	[Test]
	public void DailyRotationLeavesExpiredFilesUntilTheNextStartupCleanup()
	{
		string expired = Path.Combine(_root.FullName, "2026-12-24.log");
		string oldest = Path.Combine(_root.FullName, "2026-12-25.log");
		string recent = Path.Combine(_root.FullName, "2026-12-26.log");
		string unrelated = Path.Combine(_root.FullName, "2026-02-31.log");
		string other = Path.Combine(_root.FullName, "2026-01-01.txt");
		foreach (string file in new[] { expired, oldest, recent, unrelated, other })
		{
			File.WriteAllText(file, "existing");
		}
		Log.CleanUp();
		Log.Warn("Before midnight");
		Assert.That(File.Exists(expired), Is.False);
		Assert.That(File.Exists(oldest), Is.True);
		_now = _now.AddMinutes(1);
		Log.Warn("After midnight");
		Assert.That(File.ReadLines(Today).Single(), Does.Contain("Before midnight"));
		Assert.That(File.ReadLines(Path.Combine(_root.FullName, "2027-01-01.log")).Single(), Does.Contain("After midnight"));
		Assert.That(File.Exists(oldest), Is.True);
		Log.CleanUp();
		Assert.That(File.Exists(oldest), Is.False);
		Assert.That(File.Exists(recent), Is.True);
		Assert.That(File.Exists(unrelated), Is.True);
		Assert.That(File.Exists(other), Is.True);
	}
}
