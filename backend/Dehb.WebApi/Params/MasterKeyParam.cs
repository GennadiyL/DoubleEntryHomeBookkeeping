namespace Dehb.WebApi.Params;

public sealed record MasterKeyParam
{
	public required string MasterDatasetKey { get; init; }
}
