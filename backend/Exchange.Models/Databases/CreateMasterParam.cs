namespace Exchange.Models.Databases;

/// <summary>
/// Submits one consistent Local backup.
/// LocalDatasetKey identifies its originator.
/// The caller owns the stream through completion.
/// The service reads the edit timestamp from the backup.
/// It verifies the embedded Local key.
/// The server assigns the Master key.
/// An unchanged retry can recover a pending publication.
/// A newer backup can replace it before activation.
/// </summary>
public sealed record CreateMasterParam
{
	public required string LocalDatasetKey { get; init; }
	public required Stream Snapshot { get; init; }
}
