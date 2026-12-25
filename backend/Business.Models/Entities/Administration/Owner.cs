using Business.Core.Entities;

namespace Business.Models.Entities.Administration;

/// <summary>
/// Identifies the owner of cloud Masters.
/// Id is the registry key.
/// OwnerKey is the canonical object identifier from the validated tenant.
/// An owner can have several Masters.
/// First publication creates the owner record.
/// Deletion evidence retains the original owner.
/// The owner identity survives email changes.
/// Master counts come from the registry.
/// </summary>
public class Owner : BaseEntity
{
	public required string OwnerKey { get; set; }
}
