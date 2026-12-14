using Business.Models.Entities;
using DataAccess.Contracts.Repositories;
using DataAccess.EntityFramework.Repositories.Base;

namespace DataAccess.EntityFramework.Repositories;

internal sealed class CategoryGroupRepository : GroupRepository<CategoryGroup, Category>, ICategoryGroupRepository
{
	public CategoryGroupRepository(AppDbContext context) : base(context)
	{
	}
}
