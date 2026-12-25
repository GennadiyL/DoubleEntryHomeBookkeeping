namespace Exchange.Models.Databases;

/// <summary>
/// Lists one visible Master for the selected owner.
/// MasterDatasetKey identifies the publication.
/// State controls whether another Local can attach.
/// Discovery includes pending and active publications.
/// The server filters by authenticated ownership.
/// The client matches the result against its installation.
/// That match also uses the selected owner.
/// Local display names stay on the device.
/// </summary>
public sealed record MasterPublicInfo
{
	public required string MasterDatasetKey { get; init; }
	public required MasterPublicState State { get; init; }
}
