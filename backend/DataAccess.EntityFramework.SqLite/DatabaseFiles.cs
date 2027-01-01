using Business.Models.Constants;
using DataAccess.Contracts;
using DataAccess.EntityFramework.SqLite.Utils;
using Microsoft.Extensions.Configuration;
using Shared.Contracts;

namespace DataAccess.EntityFramework.SqLite;

/// <summary>Discovers installed databases and resolves Local and Candidate filenames by dataset key.</summary>
internal sealed class DatabaseFiles : IDatabaseFiles
{
	private readonly ISharedContext _shared;
	private readonly Lazy<string> _directory;

	public DatabaseFiles(IConfiguration configuration, ISharedContext shared)
	{
		_shared = shared;
		_directory = new(() => LocalDatabasePaths.GetDirectory(configuration[StorageValues.LocalDirectoryConfigurationKey]));
	}

	public IEnumerable<string> GetLocalKeys()
	{
		string[] files;
		try
		{
			files = _shared.DirectoryService.GetFiles(_directory.Value, "local_*.db");
		}
		catch (DirectoryNotFoundException)
		{
			yield break;
		}
		foreach (string path in files)
		{
			string key = Path.GetFileNameWithoutExtension(path)[6..];
			if (Guid.TryParseExact(key, "D", out _))
			{
				yield return key;
			}
		}
	}

	private string PathFor(string key, bool candidate)
	{
		if (!Guid.TryParseExact(key, "D", out _))
		{
			throw new ArgumentException("Invalid Local key.", nameof(key));
		}
		return Path.Combine(_directory.Value, candidate ? $"candidate_{key}.db" : $"local_{key}.db");
	}

	public string GetLocalPath(string key) => PathFor(key, false);
	public string GetCandidatePath(string key) => PathFor(key, true);
}
