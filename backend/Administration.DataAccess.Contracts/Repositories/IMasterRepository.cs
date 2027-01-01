using Business.Models.Enums;
using MasterEntity = Business.Models.Entities.Administration.Master;

namespace Administration.DataAccess.Contracts.Repositories;

public interface IMasterRepository
{
	public Task<MasterEntity?> GetById(
		Guid ownerId,
		Guid masterId,
		CancellationToken cancellationToken = default);

	public Task<IReadOnlyList<MasterEntity>> GetByOwner(
		Guid ownerId,
		MasterState state,
		CancellationToken cancellationToken = default);

	public Task<IReadOnlyList<MasterEntity>> GetByOriginator(
		Guid ownerId,
		string originatorKey,
		MasterState state,
		CancellationToken cancellationToken = default);

	public void Add(MasterEntity master);

	public Task<bool> Publish(
		Guid ownerId,
		Guid masterId,
		DateTime published,
		CancellationToken cancellationToken = default);

	public Task<bool> RecordOriginatorContact(
		Guid ownerId,
		Guid masterId,
		string originatorKey,
		DateTime contact,
		CancellationToken cancellationToken = default);

	public Task<bool> Activate(
		Guid ownerId,
		Guid masterId,
		string originatorKey,
		CancellationToken cancellationToken = default);

	public Task<bool> Delete(
		Guid ownerId,
		Guid masterId,
		CancellationToken cancellationToken = default);

	public Task<bool> DeleteIfCreated(
		Guid ownerId,
		Guid masterId,
		CancellationToken cancellationToken = default);

	public Task<bool> ExpireIfCreated(
		Guid ownerId,
		Guid masterId,
		DateTime inactiveSince,
		CancellationToken cancellationToken = default);

	public Task<bool> MarkPurgedIfExpired(
		Guid ownerId,
		Guid masterId,
		CancellationToken cancellationToken = default);

	public Task<bool> DeleteIfNew(
		Guid ownerId,
		Guid masterId,
		CancellationToken cancellationToken = default);
}
