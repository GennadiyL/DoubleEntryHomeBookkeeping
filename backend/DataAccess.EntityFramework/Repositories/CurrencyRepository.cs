using Business.Models.Entities;
using DataAccess.Contracts.Repositories;
using DataAccess.EntityFramework.Repositories.Base;

namespace DataAccess.EntityFramework.Repositories;

internal sealed class CurrencyRepository : TrackedRepository<Currency>, ICurrencyRepository
{
	public CurrencyRepository(AppDbContext context) : base(context)
	{
	}
}
