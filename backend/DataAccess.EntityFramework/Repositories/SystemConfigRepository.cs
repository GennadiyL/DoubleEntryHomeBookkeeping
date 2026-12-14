using Business.Models.Entities.Config;
using DataAccess.Contracts.Repositories;
using DataAccess.Core.EntityFramework.Behaviors;

namespace DataAccess.EntityFramework.Repositories;

internal sealed class SystemConfigRepository : Repository<AppDbContext, SystemConfig>, ISystemConfigRepository
{
	public SystemConfigRepository(AppDbContext context) : base(context)
	{
	}
}
