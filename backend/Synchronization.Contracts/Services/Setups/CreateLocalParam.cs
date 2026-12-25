namespace Synchronization.Contracts.Services.Setups;

/// <summary>
/// Supplies the client inputs for creating a Master and installing its first Local.
/// The caller generates one nonempty Local key for the entire Setup session.
/// The same key applies to retries and changes of Master selection.
/// The service generates the new Master identity separately.
/// The base currency identity comes from the permanent currency catalog.
/// Both precision values count decimal places and range from zero to four.
/// They become immutable settings of the new Master.
/// </summary>
[Obsolete("Use Synchronization.Contracts.Services.Databases.CreateLocalParam.")]
public record CreateLocalParam
{
	public required string LocalDatasetKey { get; init; }
	public required Guid BaseCurrencyId { get; init; }
	public int AmountPrecision { get; init; } = 2;
	public int RatePrecision { get; init; } = 4;
}
