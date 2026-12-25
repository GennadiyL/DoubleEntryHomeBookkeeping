namespace Synchronization.Contracts.Services.Setups;

/// <summary>
/// Describes the Local database found in the current installation.
/// Startup checks the file and the two configuration rows.
/// An available database still requires a separate recovery check.
/// Missing and critically corrupted databases allow manual Setup.
/// A locked file or denied access raises an exception.
/// An incompatible schema also raises an exception and preserves the file.
/// These values are transient and are never stored in the database.
/// </summary>
[Obsolete("Use the nullable LocalInfo returned by Databases.ILocalSetupService.GetCurrentLocal.")]
public enum StartupState
{
	LocalAvailable = 1,
	LocalMissing = 2,
	LocalCorrupted = 3
}
