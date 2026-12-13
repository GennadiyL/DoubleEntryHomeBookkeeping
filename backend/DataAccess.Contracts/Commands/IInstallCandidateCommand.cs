namespace DataAccess.Contracts.Commands;

public interface IInstallCandidateCommand
{
	/// <summary>
	/// Completes candidate journals and closes Local and Candidate units before installation.
	/// Moves the candidate into place when local.db is absent and atomically replaces an existing file.
	/// Setup authorizes replacement only for a critically corrupted Local database.
	/// Installation must not require opening the damaged database.
	/// The caller must exclude concurrent Local operations during installation.
	/// </summary>
	public Task Install(CancellationToken cancellationToken = default);
}
