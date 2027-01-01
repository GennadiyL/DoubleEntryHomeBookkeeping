namespace Business.Models.Enums;

/// <summary>
/// Tracks the publication lifecycle in the registry.
/// New reserves a key during preparation.
/// Listing excludes the incomplete publication.
/// Created identifies a durable originator download.
/// A replacement can supersede an unconfirmed creation.
/// Originator acknowledgement or synchronization activates the publication.
/// Active accepts additional registrations.
/// Deleted Masters have separate permanent records.
/// </summary>
public enum MasterState
{
	New = 1,
	Created = 2,
	Active = 3,
	Expired = 4,
	Purged = 5
}
