namespace DataAccess.Contracts.Commands;

public interface ICreateBackupCommand
{
	/// <summary>Returns a consistent Local backup. Disposing the stream removes the temporary file.</summary>
	public Task<Stream> CreateBackup(ILocalUnitOfWork local, CancellationToken cancellationToken = default);
}
