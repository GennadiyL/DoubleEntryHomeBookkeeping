using Business.Contracts.Services;
using Business.Impl.Services.Base;
using Business.Models.Entities;
using DataAccess.Contracts;
using DataAccess.Contracts.Repositories;
using Shared.Contracts;

namespace Business.Impl.Services;

internal sealed class CategoryGroupService : GroupService<CategoryGroup, Category>, ICategoryGroupService
{
	protected override ICategoryGroupRepository Repository => UnitOfWorkFactory.CreateLocal().CategoryGroupRepo;
	protected override ICategoryRepository ElementRepository => UnitOfWorkFactory.CreateLocal().CategoryRepo;

	public CategoryGroupService(ISharedContext sharedContext, IUnitOfWorkFactory unitOfWorkFactory)
		: base(sharedContext, unitOfWorkFactory)
	{
	}
}
