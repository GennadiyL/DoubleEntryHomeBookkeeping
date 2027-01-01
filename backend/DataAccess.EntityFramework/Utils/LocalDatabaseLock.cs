using Shared.Contracts;

namespace DataAccess.EntityFramework.Utils;

/// <summary>
/// Coordinates Local writes and atomic installation of a replacement file.
/// The exclusive handle covers the gap between the last transaction and replacement.
/// An overlapping writer fails before persisting changes to the outgoing file.
/// Disposing the handle releases the lock and deletes its temporary file.
/// </summary>
internal static class LocalDatabaseLock
{
	internal static IDisposable ProtectInstallation(ISharedContext shared, string path)
	{
		return shared.FileService.Open(path + ".write", new FileStreamOptions
		{
			Mode = FileMode.OpenOrCreate,
			Access = FileAccess.ReadWrite,
			Share = FileShare.None,
			Options = FileOptions.DeleteOnClose
		});
	}
}
