using Reporting.Contracts.Services.Definition;

namespace Reporting.Impl.Operations.ReportSelection;

/// <summary>
/// Resolves current classification membership for report reads.
/// Shared by preparation and calculation.
/// Applies inherited groups and explicit element overrides.
/// Unassigned remains an independent selection.
/// A null result means all live elements and Unassigned are included.
/// An empty result means nothing is selected.
/// Does not normalize or mutate saved instructions.
/// Performs no persistence or database reads.
/// </summary>
internal interface IReportSelectionOperation
{
	List<Guid?>? Select(
		ReportSelectionInfo selection,
		List<(Guid Id, Guid ParentId)> groups,
		List<(Guid Id, Guid GroupId)> elements,
		CancellationToken cancellationToken);
}
