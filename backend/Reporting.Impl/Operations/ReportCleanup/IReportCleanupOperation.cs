using Reporting.Contracts.Services.Definition;

namespace Reporting.Impl.Operations.ReportCleanup;

/// <summary>
/// Normalizes report selections against current catalog membership.
/// Receives a structurally validated definition with no conflicting overrides.
/// Returns a separate definition and separate selection collections.
/// Reads only identity and parent or group relationships.
/// Removes missing identities and redundant selection overrides.
/// Preserves meaningful selections on existing empty groups.
/// All supplies inherited selection above the root; Unassigned is independent.
/// No caller state or persistent data is modified.
/// </summary>
internal interface IReportCleanupOperation
{
	public Task<ReportDefinitionInfo> Cleanup(ReportDefinitionInfo definition, CancellationToken cancellationToken = default);
}
