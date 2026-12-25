using Business.Core.Entities;
using Business.Models.Enums;

namespace Business.Models.Entities.Administration;

/// <summary>
/// Tracks one server publication.
/// Id is the Master dataset key.
/// OwnerId scopes discovery to the validated owner.
/// OriginatorKey identifies the Local that submitted the backup.
/// LastOriginatorEdit records LocalConfig.LastLocalEdit from the snapshot submitted for this publication.
/// LastOriginatorContact starts at publication.
/// Only qualifying originator activity renews it.
/// The registry coordinates activation and deletion.
/// </summary>
public class Master : BaseEntity
{
	public Guid OwnerId { get; set; }
	public Owner? Owner { get; set; }
	public required string OriginatorKey { get; set; }
	public required MasterState State { get; set; }
	public DateTime LastOriginatorEdit { get; set; }
	public DateTime? LastOriginatorContact { get; set; }
}
