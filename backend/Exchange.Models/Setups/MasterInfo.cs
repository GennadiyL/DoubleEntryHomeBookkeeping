namespace Exchange.Models.Setups;

/// <summary>
/// Identifies one Master available for manual selection in Setup.
/// The Master service and client adapter share this projection.
/// Id is the nonempty dataset identity used by Connect.
/// Discovery checks the published object name without opening the database.
/// Registration checks the selected database before accepting the Local.
/// The listing carries neither storage paths nor configuration records.
/// A previously listed Master may become unavailable before Connect.
/// </summary>
[Obsolete("Use Exchange.Models.Databases.MasterPublicInfo.")]
public record MasterInfo
{
	public required string Id { get; init; }
}
