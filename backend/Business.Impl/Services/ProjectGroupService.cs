using Business.Contracts.Services;
using Business.Impl.Services.Base;
using Business.Models.Entities;
using DataAccess.Contracts;
using DataAccess.Contracts.Repositories;
using Shared.Contracts;

namespace Business.Impl.Services;

internal sealed class ProjectGroupService : GroupService<ProjectGroup, Project>, IProjectGroupService
{
	protected override IProjectGroupRepository Repository => UnitOfWorkFactory.CreateLocal().ProjectGroupRepo;
	protected override IProjectRepository ElementRepository => UnitOfWorkFactory.CreateLocal().ProjectRepo;

	public ProjectGroupService(ISharedContext sharedContext, IUnitOfWorkFactory unitOfWorkFactory)
		: base(sharedContext, unitOfWorkFactory)
	{
	}
}
