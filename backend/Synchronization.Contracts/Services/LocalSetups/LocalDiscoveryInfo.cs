namespace Synchronization.Contracts.Services.LocalSetups;

public sealed record LocalDiscoveryInfo
{
	public required IReadOnlyList<LocalInfo> Locals { get; init; }
	public required IReadOnlyList<UnavailableLocalInfo> Unavailable { get; init; }
}
