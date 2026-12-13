using System.Data.Common;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace DataAccess.EntityFramework.SqLite.Interceptors;

/// <summary>
/// Translates SQLite structural failures during database access.
/// Startup needs to distinguish invalid content from temporary access errors.
/// SQLITE_CORRUPT and SQLITE_NOTADB describe unusable database files.
/// A missing table or column also prevents reading required configuration.
/// Busy, locking, permission and disk errors keep their original meaning.
/// No file is changed and the underlying exception is preserved.
/// </summary>
internal sealed class CorruptDatabaseInterceptor : DbCommandInterceptor
{
	public static readonly CorruptDatabaseInterceptor Instance = new();

	public override Task CommandFailedAsync(DbCommand command, CommandErrorEventData eventData, CancellationToken cancellationToken = default)
	{
		if (eventData.Exception is SqliteException error &&
			(error.SqliteErrorCode is 11 or 26 || (error.SqliteErrorCode == 1 &&
				(error.Message.Contains("no such table:", StringComparison.Ordinal) ||
				 error.Message.Contains("no such column:", StringComparison.Ordinal)))))
		{
			throw new InvalidDataException("The database structure is damaged.", error);
		}
		return base.CommandFailedAsync(command, eventData, cancellationToken);
	}
}
