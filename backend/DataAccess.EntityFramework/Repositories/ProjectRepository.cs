using Business.Models.Entities;
using DataAccess.Contracts.Repositories;
using DataAccess.EntityFramework.Repositories.Base;

namespace DataAccess.EntityFramework.Repositories;

internal sealed class ProjectRepository : ElementRepository<ProjectGroup, Project>, IProjectRepository
{
	public ProjectRepository(AppDbContext context) : base(context)
	{
	}
}
