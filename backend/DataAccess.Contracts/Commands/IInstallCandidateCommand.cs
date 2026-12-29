namespace DataAccess.Contracts.Commands;

public interface IInstallCandidateCommand
{
	/// <summary>
	/// Completes both database journals and closes both units before ordinary synchronization
	/// replaces the existing Local database with its prepared candidate.
	/// The caller must exclude concurrent Local operations during installation.
	/// </summary>
	public Task InstallAfterSynchronization(CancellationToken cancellationToken = default);

	/// <summary>
	/// Installs a prepared initial database without opening the missing or corrupted Local.
	/// A missing destination must still be absent at the final move.
	/// </summary>
	[Obsolete("Use InstallNewLocal for a new Local or InstallAfterPublication for a standalone Local.")]
	public Task InstallInitial(bool replaceCorrupted);

	/// <summary>Installs a new Local without overwriting an existing database.</summary>
	public Task InstallNewLocal(string localDatasetKey, CancellationToken cancellationToken = default);

	/// <summary>Replaces the standalone Local only if it still matches the published backup.</summary>
	public Task InstallAfterPublication(
		string localDatasetKey,
		DateTime expectedEdit,
		CancellationToken cancellationToken = default);
}
