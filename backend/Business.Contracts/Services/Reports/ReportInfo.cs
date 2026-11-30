namespace Business.Contracts.Services.Reports;

/// <summary>
/// Contains the complete editable values of an existing report.
/// Declares its catalog fields independently of the lightweight tree record.
/// Id identifies the saved report outside its Json instructions.
/// GroupId and GroupName identify and label the containing group.
/// Json contains the complete saved report definition.
/// Reporting converts the instructions into editor values separately.
/// Reads preserve the saved instructions without selection cleanup.
/// This detached result omits synchronization revisions and flags.
/// </summary>
public record ReportInfo
{
	public Guid Id { get; set; }
	public Guid GroupId { get; set; }
	public string GroupName { get; set; } = string.Empty;
	public string Name { get; set; } = string.Empty;
	public string? Description { get; set; }
	public int Order { get; set; }
	public bool IsFavorite { get; set; }
	public string Json { get; set; } = string.Empty;
}
