namespace Synchronization.Contracts.Services.LocalSetups;

public sealed record UnavailableLocalInfo
{
	public required string LocalDatasetKey { get; init; }
	public required string FileName { get; init; }
	public required LocalReadFailure Reason { get; init; }
}
