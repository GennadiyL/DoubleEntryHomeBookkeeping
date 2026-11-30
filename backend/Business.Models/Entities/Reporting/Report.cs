using Business.Models.Entities.Base;

namespace Business.Models.Entities.Reporting;

/// <summary>
/// Stores saved report instructions within the report catalog hierarchy.
/// Inherits identity, naming, order, favorites and content tracking.
/// GroupId and Group identify the required owning group.
/// Json contains instructions rather than calculated results or a duplicate identity.
/// Business persists Json; Reporting owns conversion, validation and selection cleanup.
/// Catalog moves preserve Json; editor saves may normalize instructions even after a rename.
/// Lightweight repository reads return this type with Json empty without loading that column.
/// Calculation, export and user-interface behavior remain outside this model.
/// </summary>
public class Report : ElementEntity<ReportGroup, Report>
{
	public string Json { get; set; } = string.Empty;
}
