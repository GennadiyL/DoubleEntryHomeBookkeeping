using Business.Contracts.Services;
using Business.Contracts.Services.Currencies;
using Business.Contracts.Utils.Merging;
using Business.Contracts.Utils.Ordering;
using Business.Impl.Operations.Config;
using Business.Models.Constants;
using Business.Models.Entities;
using Business.Models.Entities.Config;
using Business.Models.Enums;
using Business.Models.Exceptions;
using DataAccess.Contracts;
using Shared.Contracts;

namespace Business.Impl.Services;

/// <summary>
/// Maintains saved currencies and their initial rates in the current dataset.
/// Uses permanent currency identities and defaults from the bundled catalog.
/// Creates each currency and its initial fallback rate in one commit.
/// Validates rates using the shared configuration operation.
/// Preserves currency identities and immutable ISO codes on editing.
/// Protects the base currency and currencies referenced by accounts.
/// Soft deletion and restoration cover all rates while preserving historical values.
/// Orders live currencies independently from their content changes.
/// </summary>
internal sealed class CurrencyService : ICurrencyService
{
	private readonly IUnitOfWorkFactory _unitOfWorkFactory;
	private readonly IConfigOperation _configOperation;
	private readonly ICurrencyCatalogService _currencyCatalog;

	public CurrencyService(
		ISharedContext sharedContext,
		IUnitOfWorkFactory unitOfWorkFactory,
		IConfigOperation configOperation,
		ICurrencyCatalogService currencyCatalog)
	{
		_unitOfWorkFactory = unitOfWorkFactory;
		_configOperation = configOperation;
		_currencyCatalog = currencyCatalog;
	}

	public async Task<Guid> Add(Guid currencyId, decimal initialRate, CancellationToken cancellationToken = default)
	{
		CurrencyProfile profile = await _currencyCatalog.GetById(currencyId, cancellationToken);
		ICollection<Currency> currencies = await _unitOfWorkFactory.CreateLocal().CurrencyRepo.GetAll(cancellationToken);
		if (currencies.Any(currency => !currency.IsDeleted() && string.Equals(currency.Code, profile.Code, StringComparison.OrdinalIgnoreCase)))
		{
			throw new InvalidCurrencyException("A currency with this ISO code already exists.");
		}
		SystemConfig config = await _configOperation.GetSystemConfig(cancellationToken);
		decimal rate = Math.Round(initialRate, config.RatePrecision, MidpointRounding.ToEven);
		if (rate <= 0 || rate > AppValues.MaxDecimal)
		{
			throw new InvalidCurrencyException("The initial rate must be positive after rounding and within the supported storage range.");
		}
		int maxOrder = currencies.Where(currency => !currency.IsDeleted()).Select(currency => currency.Order).DefaultIfEmpty(-1).Max();
		if (maxOrder == int.MaxValue)
		{
			throw new InvalidCurrencyException("The currency catalog has no available ordering position.");
		}
		Currency? currency = currencies.SingleOrDefault(item => item.Id == profile.Id);
		if ((currency is not null && !string.Equals(currency.Code, profile.Code, StringComparison.OrdinalIgnoreCase)) ||
			currencies.Any(item => item.Id != profile.Id && string.Equals(item.Code, profile.Code, StringComparison.OrdinalIgnoreCase)))
		{
			throw new InvalidCurrencyException("The stored currency identity does not match the permanent catalog identity.");
		}
		if (profile.Id == config.BaseCurrencyId && rate != 1m)
		{
			throw new InvalidCurrencyException("The base-currency rate must be one.");
		}
		CurrencyRate? initial = await _unitOfWorkFactory.CreateLocal().CurrencyRateRepo.GetByCurrencyAndDate(profile.Id, AppValues.InitialDate, cancellationToken);
		bool created = currency is null;
		ICollection<CurrencyRate> retainedRates = created
			? new List<CurrencyRate>()
			: await _unitOfWorkFactory.CreateLocal().CurrencyRateRepo.GetAllByCurrencyId(profile.Id, cancellationToken);
		currency ??= new Currency
		{
			Id = profile.Id, Code = profile.Code, Name = profile.Code, Symbol = profile.Symbol, EnglishName = profile.EnglishName,
			Order = maxOrder + 1, IsFavorite = false,
			EditRevision = null, DeleteRevision = null, ModificationType = ModificationType.None
		};
		if (created)
		{
			_unitOfWorkFactory.CreateLocal().CurrencyRepo.Add(currency);
		}
		else
		{
			currency.SetAlive();
			if (currency.Order != maxOrder + 1)
			{
				currency.Order = maxOrder + 1;
				currency.SetEditedOrder();
			}
			_unitOfWorkFactory.CreateLocal().CurrencyRepo.Update(currency);
		}
		if (initial is null)
		{
			initial = new CurrencyRate
			{
				Id = Guid.NewGuid(), CurrencyId = currency.Id, Currency = currency,
				Date = AppValues.InitialDate, Rate = rate,
				EditRevision = null, DeleteRevision = null, ModificationType = ModificationType.None
			};
			currency.Rates.Add(initial);
			_unitOfWorkFactory.CreateLocal().CurrencyRateRepo.Add(initial);
		}
		else if (created && (initial.IsDeleted() || initial.Rate != rate))
		{
			initial.SetAlive();
			initial.Rate = rate;
			initial.SetEditedContent();
			_unitOfWorkFactory.CreateLocal().CurrencyRateRepo.Update(initial);
		}
		foreach (CurrencyRate retained in retainedRates)
		{
			if (retained.IsDeleted())
			{
				retained.SetAlive();
				_unitOfWorkFactory.CreateLocal().CurrencyRateRepo.Update(retained);
			}
		}
		await _unitOfWorkFactory.CreateLocal().SaveChanges(cancellationToken);
		return currency.Id;
	}

	public async Task Update(Guid currencyId, CurrencyParam param, CancellationToken cancellationToken = default)
	{
		Currency currency = await GetActiveCurrency(currencyId, cancellationToken);
		ValidateMetadata(param);
		currency.Name = param.Name.Trim();
		currency.SetEditedContent();
		_unitOfWorkFactory.CreateLocal().CurrencyRepo.Update(currency);
		await _unitOfWorkFactory.CreateLocal().SaveChanges(cancellationToken);
	}

	public async Task Delete(Guid currencyId, CancellationToken cancellationToken = default)
	{
		Currency currency = await GetActiveCurrency(currencyId, cancellationToken);
		SystemConfig config = await _configOperation.GetSystemConfig(cancellationToken);
		if (currency.Id == config.BaseCurrencyId)
		{
			throw new InvalidCurrencyException("The base currency cannot be deleted.");
		}
		if (await _unitOfWorkFactory.CreateLocal().AccountRepo.HasByCurrencyId(currencyId, cancellationToken))
		{
			throw new InvalidCurrencyException("The currency is referenced by an account.");
		}
		ICollection<Currency> currencies = await _unitOfWorkFactory.CreateLocal().CurrencyRepo.GetAll(cancellationToken);
		List<Currency> survivors = [.. currencies.Where(item => item.Id != currencyId && !item.IsDeleted())
			.OrderBy(item => item.Order).ThenBy(item => item.Id.ToString("D"), StringComparer.Ordinal)];
		ICollection<CurrencyRate> rates = await _unitOfWorkFactory.CreateLocal().CurrencyRateRepo.GetAllByCurrencyId(currencyId, cancellationToken);
		foreach (CurrencyRate owned in rates)
		{
			owned.SetDeleted();
			_unitOfWorkFactory.CreateLocal().CurrencyRateRepo.Update(owned);
		}
		currency.SetDeleted();
		_unitOfWorkFactory.CreateLocal().CurrencyRepo.Update(currency);
		for (int index = 0; index < survivors.Count; index++)
		{
			Currency survivor = survivors[index];
			if (survivor.Order == index)
			{
				continue;
			}
			survivor.Order = index;
			survivor.SetEditedOrder();
			_unitOfWorkFactory.CreateLocal().CurrencyRepo.Update(survivor);
		}
		await _unitOfWorkFactory.CreateLocal().SaveChanges(cancellationToken);
	}

	public async Task SetOrder(Guid entityId, int order, CancellationToken cancellationToken = default)
	{
		if (order < 0)
		{
			throw new InvalidCurrencyException("A non-negative currency order is required.");
		}
		await GetActiveCurrency(entityId, cancellationToken);
		ICollection<Currency> currencies = await _unitOfWorkFactory.CreateLocal().CurrencyRepo.GetAll(cancellationToken);
		List<Currency> ordered = [.. currencies.Where(currency => !currency.IsDeleted())
			.OrderBy(currency => currency.Order).ThenBy(currency => currency.Id.ToString("D"), StringComparer.Ordinal)];
		Currency? target = ordered.SingleOrDefault(currency => currency.Id == entityId);
		if (target is null)
		{
			throw new CurrencyNotFoundException("The currency does not exist or is deleted.");
		}
		if (order >= ordered.Count)
		{
			throw new InvalidCurrencyException("The order exceeds the number of active currencies.");
		}
		Dictionary<Guid, int> originalOrders = ordered.ToDictionary(currency => currency.Id, currency => currency.Order);
		ordered.Reorder();
		ordered.SetOrder(target, order);
		List<Currency> changed = [.. ordered.Where(currency => currency.Order != originalOrders[currency.Id])];
		if (changed.Count == 0)
		{
			return;
		}
		foreach (Currency currency in changed)
		{
			currency.SetEditedOrder();
			_unitOfWorkFactory.CreateLocal().CurrencyRepo.Update(currency);
		}
		await _unitOfWorkFactory.CreateLocal().SaveChanges(cancellationToken);
	}

	public async Task SetFavoriteStatus(Guid entityId, bool isFavorite, CancellationToken cancellationToken = default)
	{
		Currency currency = await GetActiveCurrency(entityId, cancellationToken);
		if (currency.IsFavorite == isFavorite)
		{
			return;
		}
		currency.IsFavorite = isFavorite;
		currency.SetEditedContent();
		_unitOfWorkFactory.CreateLocal().CurrencyRepo.Update(currency);
		await _unitOfWorkFactory.CreateLocal().SaveChanges(cancellationToken);
	}

	public async Task<CurrencyInfo> GetById(Guid id, CancellationToken cancellationToken = default) =>
		GetInfo(await GetActiveCurrency(id, cancellationToken));

	public async Task<List<CurrencyInfo>> GetAllCurrencies(CancellationToken cancellationToken = default)
	{
		ICollection<Currency> currencies = await _unitOfWorkFactory.CreateLocal().CurrencyRepo.GetAll(cancellationToken);
		return [.. currencies.Where(currency => !currency.IsDeleted()).OrderBy(currency => currency.Order)
			.ThenBy(currency => currency.Id.ToString("D"), StringComparer.Ordinal).Select(GetInfo)];
	}

	private async Task<Currency> GetActiveCurrency(Guid currencyId, CancellationToken cancellationToken = default)
	{
		Currency? currency = await _unitOfWorkFactory.CreateLocal().CurrencyRepo.GetById(currencyId, cancellationToken);
		if (currency is null || currency.IsDeleted())
		{
			throw new CurrencyNotFoundException("The currency does not exist or is deleted.");
		}
		return currency;
	}

	private static void ValidateMetadata(CurrencyParam param)
	{
		if (param is null || string.IsNullOrWhiteSpace(param.Name) || param.Name.Trim().Length > AppValues.MaxCurrencyNameLength)
		{
			throw new InvalidCurrencyException("Currency Name must contain 1 to 6 characters.");
		}
	}

	private static CurrencyInfo GetInfo(Currency currency) => new()
	{
		Id = currency.Id, Code = currency.Code, Name = currency.Name, Symbol = currency.Symbol, EnglishName = currency.EnglishName,
		Order = currency.Order, IsFavorite = currency.IsFavorite
	};
}
