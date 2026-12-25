namespace Exchange.Models.Databases;

/// <summary>
/// Describes the states exposed by Master discovery.
/// Created is available to the originator for installation.
/// Additional registrations require Active.
/// Download alone leaves the publication in Created.
/// Acknowledgement can activate it.
/// Synchronization can also confirm installation.
/// The values match the published registry states.
/// Incomplete staging entries stay private.
/// </summary>
public enum MasterPublicState
{
	Created = 2,
	Active = 3
}
