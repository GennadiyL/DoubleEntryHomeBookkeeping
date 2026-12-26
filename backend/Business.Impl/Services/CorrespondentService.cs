using Business.Contracts.Services;
using Business.Impl.Services.Base;
using Business.Models.Entities;
using DataAccess.Contracts;
using DataAccess.Contracts.Repositories;
using Shared.Contracts;

namespace Business.Impl.Services;

internal sealed class CorrespondentService : ElementService<CorrespondentGroup, Correspondent>, ICorrespondentService
{
	protected override ICorrespondentRepository Repository => UnitOfWorkFactory.CreateLocal().CorrespondentRepo;
	protected override ICorrespondentGroupRepository GroupRepository => UnitOfWorkFactory.CreateLocal().CorrespondentGroupRepo;

	public CorrespondentService(ISharedContext sharedContext, IUnitOfWorkFactory unitOfWorkFactory)
		: base(sharedContext, unitOfWorkFactory)
	{
	}

	protected override Task<ICollection<Account>> GetReferencingAccounts(Guid elementId, CancellationToken cancellationToken = default) =>
		UnitOfWorkFactory.CreateLocal().AccountRepo.GetByCorrespondentId(elementId, cancellationToken);

	protected override void ReplaceAccountReference(Account account, Correspondent destination)
	{
		account.CorrespondentId = destination.Id;
		account.Correspondent = destination;
	}
}
