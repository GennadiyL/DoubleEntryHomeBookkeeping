using DataAccess.Contracts;
using DataAccess.Contracts.Commands;
using DataAccess.Core.EntityFramework.Contracts;
using Shared.Contracts;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace DataAccess.EntityFramework.SqLite.Commands;

/// <summary>Creates a temporary SQLite backup of the Local for Master publication.</summary>
internal sealed class CreateBackupCommand : ICreateBackupCommand
{
	private readonly IFileService _files;

	public CreateBackupCommand(IFileService files)
	{
		_files = files;
	}

	public async Task<Stream> CreateBackup(ILocalUnitOfWork local, CancellationToken cancellationToken = default)
	{
		DatabaseFacade database = ((IEntityFrameworkUnitOfWork)local).Database;
		string directory = Path.GetDirectoryName(Path.GetFullPath(database.GetDbConnection().DataSource))!;
		string path = Path.Combine(directory, $"upload_{Guid.NewGuid():N}.db");
		try
		{
			await using (SqliteConnection target = new(new SqliteConnectionStringBuilder { DataSource = path, Pooling = false }.ToString()))
			{
				await target.OpenAsync(cancellationToken);
				await database.OpenConnectionAsync(cancellationToken);
				try
				{
					((SqliteConnection)database.GetDbConnection()).BackupDatabase(target);
				}
				finally
				{
					await database.CloseConnectionAsync();
				}
			}
			cancellationToken.ThrowIfCancellationRequested();
			return _files.Open(path, new FileStreamOptions
			{
				Access = FileAccess.Read,
				Mode = FileMode.Open,
				Options = FileOptions.DeleteOnClose | FileOptions.Asynchronous
			});
		}
		catch
		{
			_files.Delete(path);
			throw;
		}
	}
}
