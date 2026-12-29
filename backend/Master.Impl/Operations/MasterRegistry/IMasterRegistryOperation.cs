using Business.Models.Entities.Administration;
using DataAccess.Contracts;
using Shared.Contracts.Storage;
using MasterEntity = Business.Models.Entities.Administration.Master;

namespace Master.Impl.Operations.MasterRegistry;

internal interface IMasterRegistryOperation
{
	public string GetOwnerKey();

	public Task<Owner?> FindOwner(CancellationToken token);

	public Task<IStorageLock> Acquire(string key, CancellationToken token);

	public Task<MasterEntity> Require(
		string key,
		string? originator,
		CancellationToken token);

	public Task Contact(
		MasterEntity row,
		bool activate,
		CancellationToken token);

	public Task<(bool Registered, bool Changed)> Cleanup(
		IMasterUnitOfWork unit,
		string? submittingKey,
		CancellationToken token);

	public Task Reclaim(
		string key,
		IStorageLock access,
		long? keep = null);
}
