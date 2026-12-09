using Reporting.Contracts.Services.Definition;
using Reporting.Contracts.Exceptions;

namespace Reporting.Impl.Operations.ReportSelection;

/// <summary>
/// Evaluates current tree membership without changing report selections.
/// Traverses parent groups before their children.
/// Uses All as the selection inherited above each root.
/// Applies explicit group and element overrides at their current location.
/// Ignores missing saved identities and preserves Unassigned independently.
/// Rejects invalid live hierarchies instead of returning partial membership.
/// Returns null when no classification predicate is necessary.
/// Serves independent preparation and calculation reads through scoped DI.
/// </summary>
internal sealed class ReportSelectionOperation : IReportSelectionOperation
{
	public List<Guid?>? Select(
		ReportSelectionInfo selection,
		List<(Guid Id, Guid ParentId)> groups,
		List<(Guid Id, Guid GroupId)> elements,
		CancellationToken cancellationToken)
	{
		HashSet<Guid> included = new(selection.IncludedGroupIds);
		HashSet<Guid> excluded = new(selection.ExcludedGroupIds);
		Dictionary<Guid, bool> states = new();
		ILookup<Guid, (Guid Id, Guid ParentId)> children = groups.Where(group => group.Id != group.ParentId).ToLookup(group => group.ParentId);
		Queue<(Guid Id, bool Inherited)> pending = new(groups.Where(group => group.Id == group.ParentId)
			.Select(group => (group.Id, selection.All)));
		while (pending.TryDequeue(out (Guid Id, bool Inherited) group))
		{
			cancellationToken.ThrowIfCancellationRequested();
			bool selected = included.Contains(group.Id) || (!excluded.Contains(group.Id) && group.Inherited);
			if (!states.TryAdd(group.Id, selected))
			{
				throw new InvalidReportDefinitionException("The classification hierarchy contains duplicate group identities.");
			}
			foreach ((Guid Id, Guid ParentId) child in children[group.Id])
			{
				pending.Enqueue((child.Id, selected));
			}
		}
		if (states.Count != groups.Count)
		{
			throw new InvalidReportDefinitionException("The classification hierarchy contains a cycle or a missing parent.");
		}
		included = new(selection.IncludedElementIds);
		excluded = new(selection.ExcludedElementIds);
		List<Guid?> result = new();
		foreach ((Guid Id, Guid GroupId) element in elements)
		{
			cancellationToken.ThrowIfCancellationRequested();
			if (!states.TryGetValue(element.GroupId, out bool inherited))
			{
				throw new InvalidReportDefinitionException("A classification element has no live containing group.");
			}
			if (included.Contains(element.Id) || (!excluded.Contains(element.Id) && inherited))
			{
				result.Add(element.Id);
			}
		}
		if (selection.IncludeUnassigned)
		{
			if (result.Count == elements.Count)
			{
				return null;
			}
			result.Add(null);
		}
		return result;
	}
}
