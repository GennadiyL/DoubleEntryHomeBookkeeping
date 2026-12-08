using Business.Contracts.Services.Trees;
using Reporting.Contracts.Services.Definition;

namespace Dehb.WinUi.Reporting;

/// <summary>
/// Edits inherited classification selection without changing catalog data.
/// Keeps group intent distinct from independently checked children.
/// Group toggles remove overrides throughout the affected subtree.
/// Root controls only the tree while All also controls Unassigned.
/// Missing identities are ignored for display and retained until serialization cleanup.
/// Partial states describe all current descendants including empty groups.
/// Summary text reflects the current tree and explicit selection intent.
/// The model contains no controls and performs no persistence operations.
/// </summary>
internal sealed class ReportSelectionModel
{
	private readonly TreeInfo _tree;
	private readonly Dictionary<Guid, Guid> _parents;
	private readonly HashSet<Guid> _groups;
	private readonly Dictionary<Guid, Guid[]> _children;
	private readonly Dictionary<Guid, bool?> _states = new();
	public ReportSelectionInfo Selection { get; private set; }
	public Guid RootId
	{
		get;
	}

	public ReportSelectionModel(TreeInfo tree, ReportSelectionInfo selection)
	{
		_tree = tree;
		RootId = tree.Groups.Single(group => group.IsRoot).Id;
		_groups = tree.Groups.Select(group => group.Id).ToHashSet();
		_parents = tree.Groups.Where(group => !group.IsRoot).ToDictionary(group => group.Id, group => group.ParentId);
		foreach (ElementInfo element in tree.Elements)
		{
			_parents.Add(element.Id, element.GroupId);
		}
		_children = _parents.GroupBy(pair => pair.Value).ToDictionary(group => group.Key, group => group.Select(pair => pair.Key).ToArray());
		Selection = new()
		{
			All = selection.All,
			IncludeUnassigned = selection.IncludeUnassigned
		};
		Selection.IncludedGroupIds.AddRange(selection.IncludedGroupIds);
		Selection.ExcludedGroupIds.AddRange(selection.ExcludedGroupIds);
		Selection.IncludedElementIds.AddRange(selection.IncludedElementIds);
		Selection.ExcludedElementIds.AddRange(selection.ExcludedElementIds);
	}

	public bool Selected(Guid id)
	{
		bool group = _groups.Contains(id);
		if ((group ? Selection.IncludedGroupIds : Selection.IncludedElementIds).Contains(id))
		{
			return true;
		}
		if ((group ? Selection.ExcludedGroupIds : Selection.ExcludedElementIds).Contains(id))
		{
			return false;
		}
		return _parents.TryGetValue(id, out Guid parent) ? Selected(parent) : Selection.All;
	}

	private bool DescendsFrom(Guid id, Guid ancestor)
	{
		while (id != ancestor && _parents.TryGetValue(id, out Guid parent))
		{
			id = parent;
		}
		return id == ancestor;
	}

	public bool? State(Guid id)
	{
		if (_states.TryGetValue(id, out bool? existing))
		{
			return existing;
		}
		if (!_children.TryGetValue(id, out Guid[]? children))
		{
			return _states[id] = Selected(id);
		}
		bool?[] states = children.Select(State).Distinct().ToArray();
		return _states[id] = states.Length == 1 ? states[0] : null;
	}

	public bool? AllState => State(RootId) is bool state && state == Selection.IncludeUnassigned ? state : null;

	private void ExpandAll()
	{
		_states.Clear();
		if (!Selection.All)
		{
			return;
		}
		Selection.All = false;
		Selection.IncludedGroupIds.Clear();
		Selection.IncludedGroupIds.Add(RootId);
	}

	public void SetUnassigned(bool value)
	{
		ExpandAll();
		Selection.IncludeUnassigned = value;
	}

	public void SetAll(bool value)
	{
		_states.Clear();
		Selection = new()
		{
			All = value,
			IncludeUnassigned = value
		};
	}

	public void Set(Guid id, bool value)
	{
		ExpandAll();
		foreach (List<Guid> ids in new[] { Selection.IncludedGroupIds, Selection.ExcludedGroupIds, Selection.IncludedElementIds, Selection.ExcludedElementIds })
		{
			ids.RemoveAll(child => DescendsFrom(child, id));
		}
		bool inherited = _parents.TryGetValue(id, out Guid parent) && Selected(parent);
		if (inherited == value)
		{
			return;
		}
		List<Guid> target = _groups.Contains(id)
			? value ? Selection.IncludedGroupIds : Selection.ExcludedGroupIds
			: value ? Selection.IncludedElementIds : Selection.ExcludedElementIds;
		target.Add(id);
	}

	public ReportSelectionInfo Export()
	{
		if (AllState == true)
		{
			return new()
			{
				All = true,
				IncludeUnassigned = true
			};
		}
		return Selection;
	}

	public string Summary()
	{
		bool any = _groups.Concat(_tree.Elements.Select(element => element.Id)).Any(Selected);
		if (!any)
		{
			return Selection.IncludeUnassigned ? "Unassigned" : "Selected none";
		}
		string suffix = Selection.IncludeUnassigned ? " + Unassigned" : "";
		if (State(RootId) == true)
		{
			return "Selected all" + suffix;
		}
		ElementInfo[] selected = _tree.Elements.Where(element => Selected(element.Id)).ToArray();
		return (_groups.Any(Selected) || selected.Length > 3 ? "Multiselection" : "Selected " + string.Join(", ", selected.Select(element => element.Name))) + suffix;
	}
}
