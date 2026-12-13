using Business.Contracts.Services.Currencies;

namespace Business.Contracts.Services;

/// <summary>
/// Provides the bundled currency catalog to Setup, Master and currency maintenance.
/// Each scope receives its own service and shares the application's read-only catalog data.
/// Catalog access works before a Local database exists.
/// Each entry has a permanent identity shared by every installation.
/// The catalog supplies metadata for creation and does not track exchange rates.
/// Reading it never creates currencies in an existing dataset.
/// ICurrencyService supplies the currencies already stored in that dataset.
/// </summary>
public interface ICurrencyCatalogService
{
	/// <summary>
	/// Lists the available currencies for base currency selection and currency creation.
	/// </summary>
	public Task<IReadOnlyList<CurrencyProfile>> GetAll(CancellationToken cancellationToken = default);

	/// <summary>
	/// Resolves a permanent catalog identity for Master initialization or currency creation.
	/// An empty identity raises ArgumentException and an unknown identity raises CurrencyNotFoundException.
	/// </summary>
	public Task<CurrencyProfile> GetById(Guid id, CancellationToken cancellationToken = default);
}
