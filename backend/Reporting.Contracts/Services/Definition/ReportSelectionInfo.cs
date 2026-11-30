namespace Reporting.Contracts.Services.Definition;

/// <summary>
/// Contains saved selection rules for one account classification dimension.
/// Group identities describe inherited selection rather than a member snapshot.
/// Element identities provide explicit inclusion and exclusion overrides.
/// IncludeUnassigned controls accounts without this classification.
/// Reads preserve missing identities; selection evaluation ignores missing references.
/// Every editor save cleans missing identities and redundant overrides.
/// Existing empty selected groups remain valid rules for future members.
/// Collections remain stable; the precedence of All versus overrides awaits implementation decisions.
/// </summary>
public record ReportSelectionInfo
{
	public List<Guid> IncludedGroupIds { get; } = new();
	public List<Guid> ExcludedGroupIds { get; } = new();
	public List<Guid> IncludedElementIds { get; } = new();
	public List<Guid> ExcludedElementIds { get; } = new();
	public bool IncludeUnassigned { get; set; }
	public bool All { get; set; }
}
