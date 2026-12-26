using Business.Contracts.Services;
using Business.Impl.Services.Base;
using Business.Models.Entities;
using DataAccess.Contracts;
using DataAccess.Contracts.Repositories;
using Shared.Contracts;

namespace Business.Impl.Services;

internal sealed class CorrespondentGroupService : GroupService<CorrespondentGroup, Correspondent>, ICorrespondentGroupService
{
	protected override ICorrespondentGroupRepository Repository => UnitOfWorkFactory.CreateLocal().CorrespondentGroupRepo;
	protected override ICorrespondentRepository ElementRepository => UnitOfWorkFactory.CreateLocal().CorrespondentRepo;

	public CorrespondentGroupService(ISharedContext sharedContext, IUnitOfWorkFactory unitOfWorkFactory)
		: base(sharedContext, unitOfWorkFactory)
	{
	}
}
