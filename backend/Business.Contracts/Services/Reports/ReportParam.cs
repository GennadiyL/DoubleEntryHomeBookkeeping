using Business.Contracts.Base.Params;

namespace Business.Contracts.Services.Reports;

/// <summary>
/// Supplies complete report values for creation or editing.
/// GroupId selects the group on Add; Update retains it and movement uses MoveToAnotherGroup.
/// Name is trimmed and nonblank; duplicates are allowed and Description is optional.
/// IsFavorite records an explicit report preference.
/// Json must be nonblank and is stored unchanged after preparation by Reporting.
/// Identity, order and synchronization metadata are not caller-editable fields.
/// Run date saves preserve all other catalog and definition values.
/// The Business service commits the mutation and tracking atomically.
/// </summary>
public record ReportParam : INamedParam, IFavoriteParam, IElementParam
{
	public Guid GroupId { get; set; }
	public bool IsFavorite { get; set; }
	public required string Name { get; set; }
	public string? Description { get; set; }
	public required string Json { get; set; }
}
