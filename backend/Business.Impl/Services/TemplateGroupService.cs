using Business.Contracts.Services;
using Business.Impl.Services.Base;
using Business.Models.Entities;
using DataAccess.Contracts;
using DataAccess.Contracts.Repositories;
using Shared.Contracts;

namespace Business.Impl.Services;

internal sealed class TemplateGroupService : GroupService<TemplateGroup, Template>, ITemplateGroupService
{
	protected override ITemplateGroupRepository Repository => UnitOfWorkFactory.CreateLocal().TemplateGroupRepo;
	protected override ITemplateRepository ElementRepository => UnitOfWorkFactory.CreateLocal().TemplateRepo;

	public TemplateGroupService(ISharedContext sharedContext, IUnitOfWorkFactory unitOfWorkFactory)
		: base(sharedContext, unitOfWorkFactory)
	{
	}
}
