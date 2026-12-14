using Business.Models.Entities;
using DataAccess.Contracts.Repositories;
using DataAccess.EntityFramework.Repositories.Base;

namespace DataAccess.EntityFramework.Repositories;

internal sealed class ProjectGroupRepository : GroupRepository<ProjectGroup, Project>, IProjectGroupRepository
{
	public ProjectGroupRepository(AppDbContext context) : base(context)
	{
	}
}
