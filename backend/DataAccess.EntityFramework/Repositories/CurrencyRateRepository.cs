using Business.Models.Entities;
using DataAccess.Contracts.Repositories;
using DataAccess.EntityFramework.Repositories.Base;
using Microsoft.EntityFrameworkCore;

namespace DataAccess.EntityFramework.Repositories;

internal sealed class CurrencyRateRepository : TrackedRepository<CurrencyRate>, ICurrencyRateRepository
{
	public CurrencyRateRepository(AppDbContext context) : base(context)
	{
	}

	public async Task<ICollection<CurrencyRate>> GetForReport(
		ICollection<Guid> currencyIds,
		DateOnly through,
		CancellationToken cancellationToken = default)
	{
		return await Entities.AsNoTracking().Where(rate =>
			currencyIds.Contains(rate.CurrencyId) && rate.DeleteRevision == null &&
			(rate.Date <= through || rate.Date == Business.Models.Constants.AppValues.InitialDate))
			.ToListAsync(cancellationToken);
	}

	public Task<CurrencyRate?> GetApplicable(Guid currencyId, DateOnly date, CancellationToken cancellationToken = default) =>
		Entities.AsNoTracking()
			.Where(item => item.CurrencyId == currencyId && item.Date <= date && item.DeleteRevision == null)
			.OrderByDescending(item => item.Date).FirstOrDefaultAsync(cancellationToken);

	public Task<CurrencyRate?> GetByCurrencyAndDate(Guid currencyId, DateOnly date, CancellationToken cancellationToken = default) =>
		Entities.AsNoTracking()
			.SingleOrDefaultAsync(item => item.CurrencyId == currencyId && item.Date == date, cancellationToken);

	public async Task<ICollection<CurrencyRate>> GetByCurrencyId(Guid currencyId, CancellationToken cancellationToken = default) =>
		await Entities.AsNoTracking()
			.Where(item => item.CurrencyId == currencyId && item.DeleteRevision == null).ToListAsync(cancellationToken);

	public async Task<ICollection<CurrencyRate>> GetAllByCurrencyId(Guid currencyId, CancellationToken cancellationToken = default) =>
		await Entities.AsNoTracking()
			.Where(item => item.CurrencyId == currencyId).ToListAsync(cancellationToken);

	public async Task<ICollection<CurrencyRate>> GetByCurrencyAndDateRange(Guid currencyId, DateOnly fromDate, DateOnly toDate, CancellationToken cancellationToken = default) =>
		await Entities.AsNoTracking()
			.Where(item => item.CurrencyId == currencyId && item.Date >= fromDate && item.Date <= toDate && item.DeleteRevision == null)
			.ToListAsync(cancellationToken);
}
