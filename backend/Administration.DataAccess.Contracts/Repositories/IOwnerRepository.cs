using Business.Models.Entities.Administration;

namespace Administration.DataAccess.Contracts.Repositories;

public interface IOwnerRepository
{
	public Task<Owner?> GetByOwnerKey(
		string ownerKey,
		CancellationToken cancellationToken = default);

	public void Add(Owner owner);
}
