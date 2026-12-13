namespace DataAccess.Contracts.Commands;

public interface IInstallCandidateCommand
{
	/// <summary>
	/// Completes both database journals and closes both units before ordinary synchronization
	/// replaces the existing Local database with its prepared candidate.
	/// The caller must exclude concurrent Local operations during installation.
	/// </summary>
	public Task Install(CancellationToken cancellationToken = default);

	/// <summary>
	/// Installs a prepared initial database without opening the missing or corrupted Local.
	/// A missing destination must still be absent at the final move.
	/// </summary>
	public Task InstallInitial(bool replaceCorrupted);
}
