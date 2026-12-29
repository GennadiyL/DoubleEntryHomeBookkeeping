using Business.Contracts.Services;
using Business.Contracts.Services.Currencies;
using Business.Models.Constants;
using Business.Models.Exceptions;
using Shared.Contracts;
using System.Text.Json;

namespace Business.Impl.Services;

/// <summary>
/// Supplies immutable profiles to the currency editor and to Master initialization.
/// Each scope uses its shared context for the first catalog read.
/// The application cache retains only validated profiles.
/// A failed load never publishes a partially verified catalog.
/// The permanent catalog identity is the only lookup key.
/// The deployment asset uses camel case for its property names.
/// No Local database is required for catalog access.
/// </summary>
internal sealed class CurrencyCatalogService : ICurrencyCatalogService
{
	private readonly ISharedContext _sharedContext;
	private readonly CurrencyCatalogCache _cache;

	public CurrencyCatalogService(ISharedContext sharedContext, CurrencyCatalogCache cache)
	{
		_sharedContext = sharedContext;
		_cache = cache;
	}

	public Task<IReadOnlyList<CurrencyProfile>> GetAll(CancellationToken cancellationToken = default) =>
		_cache.GetOrLoad(LoadProfiles, cancellationToken);

	public async Task<CurrencyProfile> GetById(Guid id, CancellationToken cancellationToken = default)
	{
		if (id == Guid.Empty)
		{
			throw new ArgumentException("A currency identity is required.", nameof(id));
		}
		IReadOnlyList<CurrencyProfile> profiles = await GetAll(cancellationToken);
		return profiles.FirstOrDefault(profile => profile.Id == id)
			?? throw new CurrencyNotFoundException($"Currency {id} is not in the catalog.");
	}

	private async Task<List<CurrencyProfile>> LoadProfiles(CancellationToken cancellationToken)
	{
		string path = Path.Combine(AppContext.BaseDirectory, "Assets", "currencies.json");
		string json = await _sharedContext.FileService.ReadAllTextAsync(path, cancellationToken);
		List<CurrencyProfile>? profiles;
		try
		{
			profiles = _sharedContext.JsonService.Deserialize<List<CurrencyProfile>>(json, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase });
		}
		catch (JsonException exception)
		{
			throw new InvalidCurrencyException("Assets/currencies.json must contain a valid currency profile array.", exception);
		}
		if (profiles is null || profiles.Count == 0 || profiles.Any(profile => profile is null ||
			profile.Id == Guid.Empty || string.IsNullOrWhiteSpace(profile.Code) || profile.Code.Length != AppValues.CurrencyCodeLength ||
			profile.Code.Any(character => character is < 'A' or > 'Z') || profile.Code == MiskValues.NoCurrencyCode ||
			string.IsNullOrWhiteSpace(profile.Symbol) || string.IsNullOrWhiteSpace(profile.EnglishName)) ||
			profiles.Select(profile => profile.Id).Distinct().Count() != profiles.Count ||
			profiles.Select(profile => profile.Code).Distinct(StringComparer.OrdinalIgnoreCase).Count() != profiles.Count)
		{
			throw new InvalidCurrencyException("Assets/currencies.json requires unique nonempty IDs, unique uppercase currency codes and display metadata.");
		}
		return profiles;
	}
}
