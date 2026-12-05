using Business.Models.Entities;
using DataAccess.Contracts.Repositories.Base;

namespace DataAccess.Contracts.Repositories;

public interface ICurrencyRateRepository : ITrackedRepository<CurrencyRate>
{
	public Task<ICollection<CurrencyRate>> GetForReport(
		ICollection<Guid> currencyIds,
		DateOnly through,
		CancellationToken cancellationToken = default);

	public Task<CurrencyRate?> GetApplicable(Guid currencyId, DateOnly date, CancellationToken cancellationToken = default);
	public Task<CurrencyRate?> GetByCurrencyAndDate(Guid currencyId, DateOnly date, CancellationToken cancellationToken = default);
	public Task<ICollection<CurrencyRate>> GetByCurrencyId(Guid currencyId, CancellationToken cancellationToken = default);
	public Task<ICollection<CurrencyRate>> GetAllByCurrencyId(Guid currencyId, CancellationToken cancellationToken = default);
	public Task<ICollection<CurrencyRate>> GetByCurrencyAndDateRange(Guid currencyId, DateOnly fromDate, DateOnly toDate, CancellationToken cancellationToken = default);
}
