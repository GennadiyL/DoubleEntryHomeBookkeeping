namespace Exchange.Models.Databases;

/// <summary>
/// Identifies domain outcomes returned by Master operations.
/// StaleCreation protects a newer publication.
/// MasterNotActive blocks premature attachment.
/// MasterDeleted requires owner-scoped evidence.
/// RegistrationRemoved identifies a definitive loss of registration.
/// Only these two definitive outcomes allow automatic disconnection.
/// MasterUnavailable preserves the link.
/// Transport failures follow the adapter error path.
/// </summary>
public enum MasterFailure
{
	StaleCreation = 1,
	MasterNotActive = 2,
	MasterDeleted = 3,
	RegistrationRemoved = 4,
	MasterUnavailable = 5
}
