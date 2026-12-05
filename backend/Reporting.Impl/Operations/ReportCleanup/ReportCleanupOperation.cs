using DataAccess.Contracts;
using Reporting.Contracts.Exceptions;
using Reporting.Contracts.Services.Definition;

namespace Reporting.Impl.Operations.ReportCleanup;

/// <summary>
/// Cleans each classification filter using current live catalog relationships.
/// Loads lightweight group and element projections from the unit of work.
/// Traverses groups from roots to descendants without recursive calls.
/// Keeps an override only when it changes inherited selection.
/// Element overrides use the selection of their current containing group.
/// Missing IDs and duplicate overrides disappear from the returned copy.
/// Empty groups retain meaningful overrides for future members.
/// The caller definition and persistent catalogs remain unchanged.
/// </summary>
internal sealed class ReportCleanupOperation : IReportCleanupOperation
{
	private readonly IAppUnitOfWork _unitOfWork;

	public ReportCleanupOperation(IAppUnitOfWork unitOfWork)
	{
		_unitOfWork = unitOfWork;
	}

	public async Task<ReportDefinitionInfo> Cleanup(ReportDefinitionInfo definition, CancellationToken cancellationToken = default)
	{
		cancellationToken.ThrowIfCancellationRequested();
		ReportSelectionInfo category = Clean(definition.Category,
			await _unitOfWork.CategoryGroupRepo.GetHierarchy(cancellationToken),
			await _unitOfWork.CategoryRepo.GetGroupAssignments(cancellationToken), cancellationToken);
		ReportSelectionInfo correspondent = Clean(definition.Correspondent,
			await _unitOfWork.CorrespondentGroupRepo.GetHierarchy(cancellationToken),
			await _unitOfWork.CorrespondentRepo.GetGroupAssignments(cancellationToken), cancellationToken);
		ReportSelectionInfo project = Clean(definition.Project,
			await _unitOfWork.ProjectGroupRepo.GetHierarchy(cancellationToken),
			await _unitOfWork.ProjectRepo.GetGroupAssignments(cancellationToken), cancellationToken);
		return new ReportDefinitionInfo
		{
			MetadataInfo = definition.MetadataInfo with { },
			Category = category, Correspondent = correspondent, Project = project
		};
	}

	private static ReportSelectionInfo Clean(ReportSelectionInfo selection,
		List<(Guid Id, Guid ParentId)> groups, List<(Guid Id, Guid GroupId)> elements,
		CancellationToken cancellationToken)
	{
		ReportSelectionInfo result = new() { All = selection.All, IncludeUnassigned = selection.IncludeUnassigned };
		HashSet<Guid> included = new(selection.IncludedGroupIds);
		HashSet<Guid> excluded = new(selection.ExcludedGroupIds);
		HashSet<Guid> keepIncluded = new();
		HashSet<Guid> keepExcluded = new();
		Dictionary<Guid, bool> states = new();
		ILookup<Guid, (Guid Id, Guid ParentId)> children = groups.Where(group => group.Id != group.ParentId)
			.ToLookup(group => group.ParentId);
		Queue<(Guid Id, bool Inherited)> pending = new(groups.Where(group => group.Id == group.ParentId)
			.Select(group => (group.Id, selection.All)));
		while (pending.TryDequeue(out var group))
		{
			cancellationToken.ThrowIfCancellationRequested();
			bool selected = included.Contains(group.Id) || (!excluded.Contains(group.Id) && group.Inherited);
			if (!states.TryAdd(group.Id, selected))
			{
				throw new InvalidReportDefinitionException("The classification hierarchy contains duplicate group identities.");
			}
			if (selected != group.Inherited)
			{
				(selected ? keepIncluded : keepExcluded).Add(group.Id);
			}
			foreach (var child in children[group.Id])
			{
				pending.Enqueue((child.Id, selected));
			}
		}
		if (states.Count != groups.Count)
		{
			throw new InvalidReportDefinitionException("The classification hierarchy contains a cycle or a missing parent.");
		}
		result.IncludedGroupIds.AddRange(selection.IncludedGroupIds.Where(keepIncluded.Contains).Distinct());
		result.ExcludedGroupIds.AddRange(selection.ExcludedGroupIds.Where(keepExcluded.Contains).Distinct());
		included = new(selection.IncludedElementIds);
		excluded = new(selection.ExcludedElementIds);
		keepIncluded.Clear();
		keepExcluded.Clear();
		foreach (var element in elements)
		{
			cancellationToken.ThrowIfCancellationRequested();
			if (!states.TryGetValue(element.GroupId, out bool inherited))
			{
				throw new InvalidReportDefinitionException("A classification element has no live containing group.");
			}
			if (included.Contains(element.Id) && !inherited)
			{
				keepIncluded.Add(element.Id);
			}
			if (excluded.Contains(element.Id) && inherited)
			{
				keepExcluded.Add(element.Id);
			}
		}
		result.IncludedElementIds.AddRange(selection.IncludedElementIds.Where(keepIncluded.Contains).Distinct());
		result.ExcludedElementIds.AddRange(selection.ExcludedElementIds.Where(keepExcluded.Contains).Distinct());
		return result;
	}
}
