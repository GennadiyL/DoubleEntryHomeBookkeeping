using Business.Models.Entities.Config;
using DataAccess.Contracts.Repositories;
using DataAccess.Core.EntityFramework.Behaviors;

namespace DataAccess.EntityFramework.Repositories;

internal sealed class LocalConfigRepository : Repository<AppDbContext, LocalConfig>, ILocalConfigRepository
{
	public LocalConfigRepository(AppDbContext context) : base(context)
	{
	}
}
