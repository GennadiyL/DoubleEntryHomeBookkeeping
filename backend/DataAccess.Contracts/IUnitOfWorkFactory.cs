namespace DataAccess.Contracts;

public interface IUnitOfWorkFactory
{
	/// <summary>
	/// Opens the scoped Master working copy in Master_{key}/master.db.
	/// Master creation, registration, synchronization and acknowledgement share this layout.
	/// </summary>
	public IMasterUnitOfWork CreateMaster(string masterDatasetKey);

	/// <summary>
	/// Disposes and removes the cached Master unit in its standard working directory.
	/// Does nothing when the unit is not cached.
	/// </summary>
	public Task CloseMaster(string masterDatasetKey);

	/// <summary>
	/// Opens master.db in the isolated working directory of a Master-side Download request.
	/// </summary>
	public IMasterUnitOfWork CreateMaster(string masterDatasetKey, string directoryPath);

	/// <summary>
	/// Disposes and removes the cached Master copy in the supplied operation directory.
	/// Does nothing when the unit is not cached.
	/// </summary>
	public Task CloseMaster(string masterDatasetKey, string directoryPath);

	/// <summary>
	/// Gets the unit of work for an existing snapshot identified by dataset and revision.
	/// This creates no snapshot file; its lifetime is owned by the factory's dependency scope.
	/// </summary>
	public ISnapshotUnitOfWork CreateSnapshot(string masterDatasetKey, long revision);

	/// <summary>
	/// Disposes and removes the cached snapshot identified by dataset and revision.
	/// Does nothing when the unit is not cached.
	/// </summary>
	public Task CloseSnapshot(string masterDatasetKey, long revision);

	/// <summary>
	/// Gets the Local unit of work cached for the current API operation.
	/// Opening the database requires an existing file and never creates an empty one.
	/// Missing files, invalid database content and access failures must remain distinguishable.
	/// Its lifetime is owned by the factory's dependency scope.
	/// </summary>
	public ILocalUnitOfWork CreateLocal();

	/// <summary>
	/// Disposes the cached Local unit and removes it so the next CreateLocal opens a new context.
	/// Does nothing when no Local unit is cached.
	/// </summary>
	public Task CloseLocal();

	/// <summary>Opens the specified Local without changing the current selection.</summary>
	public ILocalUnitOfWork CreateLocal(string? localDatasetKey);

	/// <summary>Closes the specified Local without changing the current selection.</summary>
	public Task CloseLocal(string? localDatasetKey);

	/// <summary>
	/// Gets the candidate unit cached beside the selected Local database for download preparation.
	/// The database file must already exist.
	/// </summary>
	public ICandidateUnitOfWork CreateCandidate();

	/// <summary>
	/// Disposes the cached Candidate unit and removes it before database replacement.
	/// Does nothing when no Candidate unit is cached.
	/// </summary>
	public Task CloseCandidate();

	/// <summary>Opens the specified Candidate without changing the current selection.</summary>
	public ICandidateUnitOfWork CreateCandidate(string? localDatasetKey);

	/// <summary>Closes the specified Candidate without changing the current selection.</summary>
	public Task CloseCandidate(string? localDatasetKey);

}
