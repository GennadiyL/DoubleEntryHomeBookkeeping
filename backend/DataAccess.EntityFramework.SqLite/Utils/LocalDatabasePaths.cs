using Business.Models.Constants;

namespace DataAccess.EntityFramework.SqLite.Utils;

/// <summary>Resolves the configured Local directory only when a Local operation needs it.</summary>
internal static class LocalDatabasePaths
{
	internal static string GetDirectory(string? directory)
	{
		if (string.IsNullOrWhiteSpace(directory))
		{
			throw new InvalidOperationException($"Configuration '{StorageValues.LocalDirectoryConfigurationKey}' is required.");
		}
		return Path.TrimEndingDirectorySeparator(Path.GetFullPath(directory));
	}
}
