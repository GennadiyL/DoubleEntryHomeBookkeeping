namespace Dehb.WebApi.Params;

public sealed record LocalKeyParam
{
	public required string LocalDatasetKey { get; init; }
}
