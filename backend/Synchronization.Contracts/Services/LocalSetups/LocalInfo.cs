namespace Synchronization.Contracts.Services.LocalSetups;

/// <summary>
/// Describes a usable Local on this installation.
/// LocalDatasetKey identifies its database.
/// DisplayName appears in the Local picker.
/// OwnerKey and MasterDatasetKey identify a link together.
/// Both are absent for standalone use.
/// AccountLabel comes from available account metadata.
/// A missing label does not invalidate a link.
/// Opening works offline.
/// </summary>
public sealed record LocalInfo
{
	public required string LocalDatasetKey { get; init; }
	public required string DisplayName { get; init; }
	public string? OwnerKey { get; init; }
	public string? AccountLabel { get; init; }
	public string? MasterDatasetKey { get; init; }
}
