namespace Dehb.WebApi.Params;

public sealed record ConnectLocalParam
{
	public required string MasterDatasetKey { get; init; }
	public required string LocalName { get; init; }
}
