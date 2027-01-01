using Business.Models.Entities.Administration;
using DataAccess.Contracts;
using MasterEntity = Business.Models.Entities.Administration.Master;

namespace Master.Impl.Operations.MasterRegistry;

internal interface IMasterRegistryOperation
{
	public Task<MasterAccess> AcquireOwner(CancellationToken token);

	public Task<Owner?> FindOwner(MasterAccess access);

	public Task<MasterEntity> Require(
		string key,
		string? originator,
		MasterAccess access);

	public Task Contact(
		MasterEntity row,
		bool activate,
		CancellationToken token);

	public Task<(bool Registered, bool Changed)> Cleanup(
		IMasterUnitOfWork unit,
		string? submittingKey,
		CancellationToken token);

	public Task<bool> Reclaim(
		string key,
		MasterAccess access,
		long? keep = null);
}
