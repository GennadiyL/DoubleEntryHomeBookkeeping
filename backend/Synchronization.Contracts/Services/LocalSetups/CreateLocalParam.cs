namespace Synchronization.Contracts.Services.LocalSetups;

/// <summary>
/// Supplies offline creation settings.
/// DisplayName is unique within this installation.
/// The base currency comes from the bundled catalog.
/// AmountPrecision applies to monetary amounts.
/// RatePrecision applies to exchange rates.
/// Both precision values range from zero through four.
/// Setup generates the permanent Local key.
/// Cloud publication can occur later.
/// </summary>
public sealed record CreateLocalParam
{
	public required string DisplayName { get; init; }
	public required Guid BaseCurrencyId { get; init; }
	public int AmountPrecision { get; init; } = 2;
	public int RatePrecision { get; init; } = 4;
}
