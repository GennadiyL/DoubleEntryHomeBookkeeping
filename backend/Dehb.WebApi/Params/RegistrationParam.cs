namespace Dehb.WebApi.Params;

public sealed record RegistrationParam
{
	public required string MasterDatasetKey { get; init; }
	public required string LocalDatasetKey { get; init; }
}
