using System.Text.Json;
using System.Text.Json.Nodes;
using Business.Models.Constants;
using DataAccess.Contracts;
using DataAccess.EntityFramework.SqLite.Utils;
using Microsoft.Extensions.Configuration;
using Shared.Contracts;

namespace DataAccess.EntityFramework.SqLite;

/// <summary>Reads the installation selection and replaces settings.json atomically after a successful open.</summary>
internal sealed class LocalSettings : ILocalSettings
{
	private const string Selection = "lastOpenedLocalDatasetKey";
	private readonly ISharedContext _shared;
	private readonly IDatabaseFiles _files;
	private readonly Lazy<string> _settings;

	public LocalSettings(
		IConfiguration configuration,
		ISharedContext shared,
		IDatabaseFiles files)
	{
		_shared = shared;
		_files = files;
		_settings = new(() =>
		{
			string directory = LocalDatabasePaths.GetDirectory(configuration[StorageValues.LocalDirectoryConfigurationKey]);
			string root = Path.GetFileName(directory).Equals("Databases", StringComparison.OrdinalIgnoreCase)
				? Path.GetDirectoryName(directory)! : directory;
			return Path.Combine(
				root,
				"Assets",
				"settings.json");
		});
	}

	private JsonObject ReadSettings()
	{
		try
		{
			if (_shared.FileService.Exists(_settings.Value))
			{
				return JsonNode.Parse(_shared.FileService.ReadAllText(_settings.Value)) as JsonObject ?? new();
			}
		}
		catch (JsonException)
		{
			// A damaged preference must not prevent discovery of installed databases.
		}
		return new();
	}

	public string? GetCurrentKey() =>
		ReadSettings()[Selection] is JsonValue value && value.TryGetValue(out string? key) &&
		Guid.TryParseExact(key, "D", out _) ? key : null;

	public void SetCurrentKey(string key)
	{
		if (!_shared.FileService.Exists(_files.GetLocalPath(key)))
		{
			throw new FileNotFoundException("The selected database is missing.");
		}
		JsonObject settings = ReadSettings();
		settings[Selection] = key;
		_shared.DirectoryService.CreateDirectory(Path.GetDirectoryName(_settings.Value)!);
		string temporary = _settings.Value + Guid.NewGuid().ToString("N");
		try
		{
			_shared.FileService.WriteAllText(temporary, settings.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
			_shared.FileService.Move(
				temporary,
				_settings.Value,
				true);
		}
		finally
		{
			_shared.FileService.Delete(temporary);
		}
	}
}
