using System.Globalization;
using System.Text;
using Microsoft.Extensions.Configuration;
using NLog.Layouts;
using NLog.Targets;
using Shared.Contracts;

namespace Shared.NLog.Logging;

/// <summary>
/// Manages a host's daily JSON Lines files in its configured directory.
/// The application base directory anchors relative paths independently of the working directory.
/// Filenames and cleanup use local calendar dates from the same clock as the events.
/// The host explicitly requests cleanup once at startup.
/// Only dated log files outside the retention window are eligible for removal.
/// Locked files remain eligible at the next startup.
/// Daily file rotation continues independently of cleanup.
/// </summary>
internal sealed class LogFiles
{
	private const int RetainedDays = 7;
	private const string DatePattern = "yyyy-MM-dd";
	private readonly string _directory;
	private readonly IDirectoryService _directoryService;
	private readonly IFileService _fileService;

	public LogFiles(
		IConfiguration configuration,
		IDirectoryService directoryService,
		IFileService fileService)
	{
		string? directory = configuration["NLog:Directory"];
		_directory = Path.GetFullPath(string.IsNullOrWhiteSpace(directory) ? "Logs" : directory, AppContext.BaseDirectory);
		_directoryService = directoryService;
		_fileService = fileService;
	}

	public FileTarget CreateTarget() => new("daily")
	{
		FileName = Layout.FromMethod(entry => Path.Combine(_directory, entry.TimeStamp.ToString(DatePattern, CultureInfo.InvariantCulture) + ".log")),
		Layout = new JsonLayout { IncludeEventProperties = true, SuppressSpaces = true },
		Encoding = new UTF8Encoding(false),
		KeepFileOpen = false
	};

	public void CleanUp(DateOnly today)
	{
		DateOnly oldest = today.AddDays(1 - RetainedDays);
		try
		{
			_directoryService.CreateDirectory(_directory);
			foreach (string path in _directoryService.EnumerateFiles(_directory, "????-??-??.log"))
			{
				DeleteIfExpired(path, oldest);
			}
		}
		catch (Exception error) when (error is IOException or UnauthorizedAccessException)
		{
		}
	}

	private void DeleteIfExpired(string path, DateOnly oldest)
	{
		if (!DateOnly.TryParseExact(
			Path.GetFileNameWithoutExtension(path),
			DatePattern,
			CultureInfo.InvariantCulture,
			DateTimeStyles.None,
			out DateOnly date) ||
			date >= oldest)
		{
			return;
		}

		try
		{
			_fileService.Delete(path);
		}
		catch (Exception error) when (error is IOException or UnauthorizedAccessException)
		{
		}
	}
}
