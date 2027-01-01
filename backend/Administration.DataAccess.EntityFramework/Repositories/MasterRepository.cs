using Administration.DataAccess.Contracts.Repositories;
using Business.Models.Enums;
using DataAccess.Core.EntityFramework.Behaviors;
using Microsoft.EntityFrameworkCore;
using MasterEntity = Business.Models.Entities.Administration.Master;

namespace Administration.DataAccess.EntityFramework.Repositories;

/// <summary>
/// Provides Master persistence for the scoped administration unit of work.
/// All queries and mutations include the supplied owner identity.
/// Publication and cleanup compare the current state in the database.
/// Reads execute on the server without tracking results.
/// Inserts are staged until SaveChanges.
/// Conditional writes execute immediately and report affected rows.
/// The calling service owns transaction and retry decisions.
/// </summary>
internal sealed class MasterRepository : Repository<AdministrationDbContext, MasterEntity>, IMasterRepository
{
	public MasterRepository(AdministrationDbContext context) : base(context)
	{
	}

	private IQueryable<MasterEntity> ById(Guid ownerId, Guid masterId) =>
		Entities.AsNoTracking().Where(row => row.OwnerId == ownerId && row.Id == masterId);

	private IQueryable<MasterEntity> ByState(Guid ownerId, MasterState state) =>
		Entities.AsNoTracking().Where(row => row.OwnerId == ownerId && row.State == state);

	public Task<MasterEntity?> GetById(
		Guid ownerId,
		Guid masterId,
		CancellationToken cancellationToken = default) =>
		ById(ownerId, masterId).SingleOrDefaultAsync(cancellationToken);

	public async Task<IReadOnlyList<MasterEntity>> GetByOwner(
		Guid ownerId,
		MasterState state,
		CancellationToken cancellationToken = default) =>
		await ByState(ownerId, state).ToListAsync(cancellationToken);

	public async Task<IReadOnlyList<MasterEntity>> GetByOriginator(
		Guid ownerId,
		string originatorKey,
		MasterState state,
		CancellationToken cancellationToken = default) =>
		await ByState(ownerId, state).Where(row => row.OriginatorKey == originatorKey).ToListAsync(cancellationToken);

	public async Task<bool> Publish(
		Guid ownerId,
		Guid masterId,
		DateTime published,
		CancellationToken cancellationToken = default) =>
		await ById(ownerId, masterId)
			.Where(row => row.State == MasterState.New)
			.ExecuteUpdateAsync(setters => setters
				.SetProperty(row => row.State, MasterState.Created)
				.SetProperty(row => row.LastOriginatorContact, published), cancellationToken) == 1;

	public async Task<bool> RecordOriginatorContact(
		Guid ownerId,
		Guid masterId,
		string originatorKey,
		DateTime contact,
		CancellationToken cancellationToken = default) =>
		await ById(ownerId, masterId)
			.Where(row => row.State == MasterState.Created &&
				row.OriginatorKey == originatorKey &&
				row.LastOriginatorContact < contact)
			.ExecuteUpdateAsync(setters => setters.SetProperty(row => row.LastOriginatorContact, contact), cancellationToken) == 1;

	public async Task<bool> Activate(
		Guid ownerId,
		Guid masterId,
		string originatorKey,
		CancellationToken cancellationToken = default) =>
		await ById(ownerId, masterId)
			.Where(row => row.State == MasterState.Created && row.OriginatorKey == originatorKey)
			.ExecuteUpdateAsync(setters => setters.SetProperty(row => row.State, MasterState.Active), cancellationToken) == 1;

	public async Task<bool> Delete(
		Guid ownerId,
		Guid masterId,
		CancellationToken cancellationToken = default) =>
		await ById(ownerId, masterId)
			.Where(row => row.State == MasterState.Created || row.State == MasterState.Active)
			.ExecuteDeleteAsync(cancellationToken) == 1;

	public async Task<bool> DeleteIfCreated(
		Guid ownerId,
		Guid masterId,
		CancellationToken cancellationToken = default) =>
		await ById(ownerId, masterId)
			.Where(row => row.State == MasterState.Created)
			.ExecuteDeleteAsync(cancellationToken) == 1;

	public async Task<bool> ExpireIfCreated(
		Guid ownerId,
		Guid masterId,
		DateTime inactiveSince,
		CancellationToken cancellationToken = default) =>
		await ById(ownerId, masterId)
			.Where(row => row.State == MasterState.Created && row.LastOriginatorContact <= inactiveSince)
			.ExecuteUpdateAsync(setters => setters.SetProperty(row => row.State, MasterState.Expired), cancellationToken) == 1;

	public async Task<bool> MarkPurgedIfExpired(
		Guid ownerId,
		Guid masterId,
		CancellationToken cancellationToken = default) =>
		await ById(ownerId, masterId)
			.Where(row => row.State == MasterState.Expired)
			.ExecuteUpdateAsync(setters => setters.SetProperty(row => row.State, MasterState.Purged), cancellationToken) == 1;

	public async Task<bool> DeleteIfNew(
		Guid ownerId,
		Guid masterId,
		CancellationToken cancellationToken = default) =>
		await ById(ownerId, masterId).Where(row => row.State == MasterState.New).ExecuteDeleteAsync(cancellationToken) == 1;
}
