using DataAccess.Contracts.Repositories;
using DataAccess.Core.Behaviors;
using DataAccess.EntityFramework.Repositories.Base;
using DataAccess.EntityFramework.Models;
using Microsoft.EntityFrameworkCore;
using CurrencyRateEntity = Business.Models.Entities.CurrencyRate;

namespace DataAccess.EntityFramework.Repositories;

internal sealed class CurrencyRateRepository : TrackedRepository<CurrencyRateEntity, CurrencyRate>, ICurrencyRateRepository
{
	public CurrencyRateRepository(AppDbContext context, IMapper mapper) : base(context, mapper)
	{
	}

	public async Task<ICollection<CurrencyRateEntity>> GetForReport(
		ICollection<Guid> currencyIds,
		DateOnly through,
		CancellationToken cancellationToken = default)
	{
		List<CurrencyRate> rates = await Entities.AsNoTracking().Where(rate =>
			currencyIds.Contains(rate.CurrencyId) && rate.DeleteRevision == null &&
			(rate.Date <= through || rate.Date == Business.Models.Constants.AppValues.InitialDate))
			.ToListAsync(cancellationToken);
		return Mapper.Map<CurrencyRate, CurrencyRateEntity>(rates);
	}

	public async Task<CurrencyRateEntity?> GetApplicable(Guid currencyId, DateOnly date, CancellationToken cancellationToken = default)
	{
		CurrencyRate? rate = await Entities.AsNoTracking()
			.Where(item => item.CurrencyId == currencyId && item.Date <= date && item.DeleteRevision == null)
			.OrderByDescending(item => item.Date).FirstOrDefaultAsync(cancellationToken);
		return rate is null ? null : Mapper.Map<CurrencyRate, CurrencyRateEntity>(rate);
	}

	public async Task<CurrencyRateEntity?> GetByCurrencyAndDate(Guid currencyId, DateOnly date, CancellationToken cancellationToken = default)
	{
		CurrencyRate? rate = await Entities.AsNoTracking()
			.SingleOrDefaultAsync(item => item.CurrencyId == currencyId && item.Date == date, cancellationToken);
		return rate is null ? null : Mapper.Map<CurrencyRate, CurrencyRateEntity>(rate);
	}

	public async Task<ICollection<CurrencyRateEntity>> GetByCurrencyId(Guid currencyId, CancellationToken cancellationToken = default)
	{
		List<CurrencyRate> rates = await Entities.AsNoTracking()
			.Where(item => item.CurrencyId == currencyId && item.DeleteRevision == null).ToListAsync(cancellationToken);
		return Mapper.Map<CurrencyRate, CurrencyRateEntity>(rates);
	}

	public async Task<ICollection<CurrencyRateEntity>> GetAllByCurrencyId(Guid currencyId, CancellationToken cancellationToken = default)
	{
		List<CurrencyRate> rates = await Entities.AsNoTracking()
			.Where(item => item.CurrencyId == currencyId).ToListAsync(cancellationToken);
		return Mapper.Map<CurrencyRate, CurrencyRateEntity>(rates);
	}

	public async Task<ICollection<CurrencyRateEntity>> GetByCurrencyAndDateRange(Guid currencyId, DateOnly fromDate, DateOnly toDate, CancellationToken cancellationToken = default)
	{
		List<CurrencyRate> rates = await Entities.AsNoTracking()
			.Where(item => item.CurrencyId == currencyId && item.Date >= fromDate && item.Date <= toDate && item.DeleteRevision == null)
			.ToListAsync(cancellationToken);
		return Mapper.Map<CurrencyRate, CurrencyRateEntity>(rates);
	}
}
