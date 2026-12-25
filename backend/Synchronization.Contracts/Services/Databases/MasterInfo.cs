using Exchange.Models.Databases;

namespace Synchronization.Contracts.Services.Databases;

/// <summary>
/// Combines discovery with installation state.
/// Master comes from the selected account.
/// MatchingLocal is resolved on this device.
/// Both owner and Master keys must match.
/// A match offers opening the existing database.
/// This preserves its pending edits.
/// An unmatched active entry permits first attachment.
/// Created entries remain visible during activation.
/// </summary>
public sealed record MasterInfo
{
	public required MasterPublicInfo Master { get; init; }
	public LocalInfo? MatchingLocal { get; init; }
}
