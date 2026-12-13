namespace Business.Contracts.Services.Currencies;

/// <summary>
/// Describes one entry in the bundled currency catalog.
/// Id is permanent across installations and catalog updates.
/// Setup uses it for the base currency of a new Master.
/// Currency maintenance supplies the same identity when adding a currency.
/// Code, English name and symbol come from the catalog asset.
/// Availability does not imply membership in the open dataset.
/// Exchange rates and user preferences belong to the dataset.
/// </summary>
public record CurrencyProfile
{
	public required Guid Id { get; init; }
	public required string Code { get; init; }
	public required string EnglishName { get; init; }
	public required string Symbol { get; init; }
}
