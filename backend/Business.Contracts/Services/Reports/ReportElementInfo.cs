using Business.Contracts.Services.Trees;

namespace Business.Contracts.Services.Reports;

/// <summary>
/// Describes one report for catalog browsing and selection.
/// Inherits the common lightweight catalog element fields.
/// GroupId connects the report to its organizational group.
/// GroupName supplies the current group label.
/// Order and IsFavorite support tree maintenance.
/// Json is excluded from both the query and this result.
/// Full editable instructions require a separate GetById read.
/// This detached record exposes no synchronization metadata.
/// </summary>
public record ReportElementInfo : ElementInfo
{
}
