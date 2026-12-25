using Business.Core.Entities;

namespace Business.Models.Entities.Administration;

/// <summary>
/// Retains evidence of an explicit deletion.
/// Id is the former Master dataset key.
/// OwnerId identifies the original owner.
/// The registry writes this evidence when it removes the live entry.
/// Repeated deletion can recognize the original result.
/// Offline Locals can query the result on their next synchronization.
/// File cleanup can complete separately.
/// The record survives registration expiry.
/// </summary>
public class DeletedMaster : BaseEntity
{
	public Guid OwnerId { get; set; }
	public Owner? Owner { get; set; }
}
