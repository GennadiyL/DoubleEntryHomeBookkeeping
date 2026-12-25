namespace Exchange.Models.Setups;

/// <summary>
/// Carries the immutable inputs for publishing a new Master.
/// The client supplies a nonempty identity for the creation attempt.
/// The Master resolves the permanent currency identity against its own catalog.
/// Amount and rate precision each range from zero to four decimal places.
/// Replaying the same identity and settings preserves the published dataset.
/// Conflicting settings cannot replace an existing Master.
/// Registration receives the Local identity in a separate call.
/// </summary>
[Obsolete("Use Exchange.Models.Databases.CreateMasterParam.")]
public record CreateMasterParam
{
	public required string MasterId { get; init; }
	public required Guid BaseCurrencyId { get; init; }
	public required int AmountPrecision { get; init; }
	public required int RatePrecision { get; init; }
}
