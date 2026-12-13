using Business.Core.Entities;

namespace Business.Models.Exceptions;

/// <summary>
/// Reports a database schema unsupported by the running component.
/// Setup and Synchronization share this exception.
/// ExpectedVersion identifies the schema supported by the component.
/// ActualVersion is the version read from the database.
/// A mismatch blocks access without authorizing replacement or migration.
/// Startup preserves the Local database and prevents normal use.
/// A failed Master compatibility check leaves registrations unchanged.
/// </summary>
public sealed class IncompatibleSchemaException : BaseException
{
	public int ExpectedVersion { get; }
	public int ActualVersion { get; }

	public IncompatibleSchemaException(int expectedVersion, int actualVersion) : this(expectedVersion, actualVersion, null)
	{
	}

	public IncompatibleSchemaException(int expectedVersion, int actualVersion, Exception? innerException)
		: base($"Unsupported database schema version {actualVersion}. Expected version {expectedVersion}.", innerException)
	{
		ExpectedVersion = expectedVersion;
		ActualVersion = actualVersion;
	}
}
