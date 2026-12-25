using Business.Models.Entities.Administration;

namespace Administration.DataAccess.Contracts.Repositories;

public interface IDeletedMasterRepository
{
	public Task<bool> Exists(
		Guid ownerId,
		Guid masterId,
		CancellationToken cancellationToken = default);

	public void Add(DeletedMaster deletedMaster);
}
