using Business.Contracts.Services.Trees;

namespace Business.Contracts.Services.Reports;

/// <summary>
/// Contains the live report hierarchy for browsing and selection.
/// Groups includes the protected root exactly once.
/// Elements includes reports assigned to any live group, including the root.
/// ParentId and GroupId connect the separate flat collections.
/// Collection instances remain stable and retain catalog ordering.
/// Report rows contain catalog fields without Json instructions.
/// The underlying query must omit Json rather than discard it after loading.
/// This detached read result saves nothing and exposes no tracking fields.
/// </summary>
public record ReportTreeInfo
{
	public List<GroupInfo> Groups { get; } = new();
	public List<ReportElementInfo> Elements { get; } = new();
}
