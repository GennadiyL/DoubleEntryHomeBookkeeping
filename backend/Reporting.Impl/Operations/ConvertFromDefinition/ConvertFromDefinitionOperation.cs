using System.Text.Json;
using DataAccess.Contracts;
using Reporting.Contracts.Exceptions;
using Reporting.Contracts.Services.Definition;
using Reporting.Contracts.Validation;
using Shared.Contracts;
using Shared.Contracts.Json;

namespace Reporting.Impl.Operations.ConvertFromDefinition;

/// <summary>
/// Converts a validated report definition into saved Json instructions.
/// Owns optional selection cleanup rather than delegating to a separate operation.
/// Reads current hierarchy relationships only when cleanup is requested.
/// Removes missing identities and redundant overrides from a copy.
/// Preserves meaningful empty groups and independent Unassigned selection.
/// Serializes numeric enums and nullable date intent.
/// Common validation is shared with conversion to a definition.
/// Does not persist Json or mutate the caller definition.
/// </summary>
internal sealed class ConvertFromDefinitionOperation : IConvertFromDefinitionOperation
{
	private readonly ISharedContext _sharedContext;
	private readonly IReportDefinitionValidator _validator;
	private readonly IUnitOfWorkFactory _unitOfWorkFactory;

	public ConvertFromDefinitionOperation(
		ISharedContext sharedContext,
		IUnitOfWorkFactory unitOfWorkFactory,
		IReportDefinitionValidator validator)
	{
		_sharedContext = sharedContext;
		_validator = validator;
		_unitOfWorkFactory = unitOfWorkFactory;
	}

	public async Task<string> ConvertFromDefinition(
		ReportDefinitionInfo definition,
		bool cleanupSelections,
		CancellationToken cancellationToken = default)
	{
		cancellationToken.ThrowIfCancellationRequested();
		_validator.Validate(definition);
		ReportDefinitionInfo prepared = cleanupSelections
			? await Cleanup(definition, cancellationToken)
			: definition;
		cancellationToken.ThrowIfCancellationRequested();
		JsonSerializerOptions options = JsonSerializerOptionsFactory.Create(
			isWriteIndented: false,
			isPropertyNameCaseInsensitive: false,
			isCamelCase: false,
			isEnumConvertToString: false);
		return _sharedContext.JsonService.Serialize(prepared, options);
	}

	private async Task<ReportDefinitionInfo> Cleanup(ReportDefinitionInfo definition, CancellationToken cancellationToken = default)
	{
		cancellationToken.ThrowIfCancellationRequested();
		ReportSelectionInfo category = Clean(
			definition.Category,
			await _unitOfWorkFactory.CreateLocal().CategoryGroupRepo.GetHierarchy(cancellationToken),
			await _unitOfWorkFactory.CreateLocal().CategoryRepo.GetGroupAssignments(cancellationToken),
			cancellationToken);
		ReportSelectionInfo correspondent = Clean(
			definition.Correspondent,
			await _unitOfWorkFactory.CreateLocal().CorrespondentGroupRepo.GetHierarchy(cancellationToken),
			await _unitOfWorkFactory.CreateLocal().CorrespondentRepo.GetGroupAssignments(cancellationToken),
			cancellationToken);
		ReportSelectionInfo project = Clean(
			definition.Project,
			await _unitOfWorkFactory.CreateLocal().ProjectGroupRepo.GetHierarchy(cancellationToken),
			await _unitOfWorkFactory.CreateLocal().ProjectRepo.GetGroupAssignments(cancellationToken),
			cancellationToken);
		return new ReportDefinitionInfo
		{
			MetadataInfo = definition.MetadataInfo with { },
			Category = category, Correspondent = correspondent, Project = project
		};
	}

	private static ReportSelectionInfo Clean(
		ReportSelectionInfo selection,
		List<(Guid Id, Guid ParentId)> groups,
		List<(Guid Id, Guid GroupId)> elements,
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
		while (pending.TryDequeue(out (Guid Id, bool Inherited) group))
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
			foreach ((Guid Id, Guid ParentId) child in children[group.Id])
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
		foreach ((Guid Id, Guid GroupId) element in elements)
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
