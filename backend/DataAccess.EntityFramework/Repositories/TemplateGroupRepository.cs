using Business.Models.Entities;
using DataAccess.Contracts.Repositories;
using DataAccess.EntityFramework.Repositories.Base;

namespace DataAccess.EntityFramework.Repositories;

internal sealed class TemplateGroupRepository : GroupRepository<TemplateGroup, Template>, ITemplateGroupRepository
{
	public TemplateGroupRepository(AppDbContext context) : base(context)
	{
	}
}
