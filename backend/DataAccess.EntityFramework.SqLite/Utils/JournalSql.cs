using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace DataAccess.EntityFramework.SqLite.Utils;

/// <summary>
/// Completes SQLite journaling before the database file is moved.
/// Both Local and Candidate installation use the caller's connection.
/// The owning unit must have completed its transaction.
/// SQLite must confirm DELETE mode before installation continues.
/// The caller closes the unit of work before replacing the file.
/// </summary>
internal static class JournalSql
{
	internal static async Task CompleteJournal(DatabaseFacade database, CancellationToken cancellationToken)
	{
		if (database.CurrentTransaction is not null)
		{
			throw new InvalidOperationException("Candidate installation requires completed transactions.");
		}
		await database.OpenConnectionAsync(cancellationToken);
		await using System.Data.Common.DbCommand command = database.GetDbConnection().CreateCommand();
		command.CommandText = "PRAGMA journal_mode=DELETE;";
		if (!string.Equals(
			(string?)await command.ExecuteScalarAsync(cancellationToken),
			"delete",
			StringComparison.OrdinalIgnoreCase))
		{
			throw new IOException("The database journal could not be completed before installation.");
		}
	}
}
