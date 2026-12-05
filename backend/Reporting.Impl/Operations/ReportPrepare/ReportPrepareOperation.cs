using Business.Models.Enums;
using Business.Models.Exceptions;
using DataAccess.Contracts;
using Reporting.Contracts.Exceptions;
using Reporting.Contracts.Services.Definition;
using Reporting.Contracts.Services.Preparation;
using Reporting.Contracts.Services.Reports;
using Reporting.Impl.Operations.ConvertToDefinition;
using Shared.Contracts;

namespace Reporting.Impl.Operations.ReportPrepare;

/// <summary>
/// Resolves report run dates and estimates the requested calendar range.
/// Reads saved instructions and current classification relationships.
/// Applies inherited selection, explicit overrides and independent Unassigned flags.
/// Filters live accounts by OR within dimensions and AND between dimensions.
/// Finds the earliest confirmed non-deleted matching transaction without loading entries.
/// Estimates size before hiding periods and requests confirmation above the threshold.
/// Empty eligible history produces a zero estimate without confirmation.
/// No preparation read cleans selections, persists dates or opens a transaction.
/// </summary>
internal sealed class ReportPrepareOperation : IReportPrepareOperation
{
	internal const int ReportMaxPeriods = 60;
	private readonly ISharedContext _sharedContext;
	private readonly IAppUnitOfWork _unitOfWork;
	private readonly IConvertToDefinitionOperation _convert;

	public ReportPrepareOperation(
		ISharedContext sharedContext,
		IAppUnitOfWork unitOfWork,
		IConvertToDefinitionOperation convert)
	{
		_sharedContext = sharedContext;
		_unitOfWork = unitOfWork;
		_convert = convert;
	}

	public async Task<ReportPreparationInfo> Prepare(ReportRunInput command, CancellationToken cancellationToken = default)
	{
		cancellationToken.ThrowIfCancellationRequested();
		if (command is null || command.ReportId == Guid.Empty)
		{
			throw new InvalidReportDefinitionException("A saved report identity is required.");
		}
		DateOnly to = command.To ?? DateOnly.FromDateTime(_sharedContext.DateTimeService.Today);
		if (command.From.HasValue && command.From.Value > to)
		{
			throw new InvalidReportDefinitionException("The report start date must not follow its end date.");
		}
		var report = await _unitOfWork.ReportRepo.GetById(command.ReportId, cancellationToken);
		if (report is null || report.DeleteRevision.HasValue)
		{
			throw new ElementNotFoundException("The report does not exist or is deleted.");
		}
		ReportDefinitionInfo definition = await _convert.ConvertToDefinition(report.Json, cancellationToken);
		ReportPreparationInfo result = new() { EffectiveFrom = command.From, EffectiveTo = to };
		List<Guid?>? categories = Select(
			definition.Category,
			await _unitOfWork.CategoryGroupRepo.GetHierarchy(cancellationToken),
			await _unitOfWork.CategoryRepo.GetGroupAssignments(cancellationToken),
			cancellationToken);
		List<Guid?>? correspondents = Select(
			definition.Correspondent,
			await _unitOfWork.CorrespondentGroupRepo.GetHierarchy(cancellationToken),
			await _unitOfWork.CorrespondentRepo.GetGroupAssignments(cancellationToken),
			cancellationToken);
		List<Guid?>? projects = Select(
			definition.Project,
			await _unitOfWork.ProjectGroupRepo.GetHierarchy(cancellationToken),
			await _unitOfWork.ProjectRepo.GetGroupAssignments(cancellationToken),
			cancellationToken);
		if (categories?.Count == 0 || correspondents?.Count == 0 || projects?.Count == 0)
		{
			result.NoMatchingData = true;
			result.Warnings.Add("No matching data: a classification filter selects no elements or unassigned accounts.");
			return result;
		}
		List<Guid> accounts = await _unitOfWork.AccountRepo.GetIdsByClassifications(
			categories,
			correspondents,
			projects,
			cancellationToken);
		DateTime? first = accounts.Count == 0 ? null : await _unitOfWork.TransactionEntryRepo.GetFirstConfirmedDate(accounts, cancellationToken);
		if (!first.HasValue)
		{
			result.NoMatchingData = true;
			return result;
		}
		DateOnly firstDate = DateOnly.FromDateTime(DateTime.SpecifyKind(first.Value, DateTimeKind.Utc).ToLocalTime());
		result.EffectiveFrom ??= firstDate;
		if (result.EffectiveFrom.Value > to || firstDate > to)
		{
			result.NoMatchingData = true;
			return result;
		}
		int divisor = definition.MetadataInfo.Period switch
		{
			ReportPeriod.Day => 1,
			ReportPeriod.Week => 7,
			ReportPeriod.Month => 30,
			ReportPeriod.Year => 365,
			_ => throw new InvalidReportDefinitionException("The report period is invalid.")
		};
		result.EstimatedPeriods = (to.DayNumber - result.EffectiveFrom.Value.DayNumber) / (decimal)divisor;
		result.RequiresConfirmation = result.EstimatedPeriods > ReportMaxPeriods;
		if (result.RequiresConfirmation)
		{
			result.Warnings.Add("The report exceeds the estimated period limit. Confirmation is required.");
		}
		return result;
	}

	private List<Guid?>? Select(
		ReportSelectionInfo selection,
		List<(Guid Id, Guid ParentId)> groups,
		List<(Guid Id, Guid GroupId)> elements,
		CancellationToken cancellationToken)
	{
		HashSet<Guid> included = new(selection.IncludedGroupIds);
		HashSet<Guid> excluded = new(selection.ExcludedGroupIds);
		Dictionary<Guid, bool> states = new();
		var children = groups.Where(group => group.Id != group.ParentId).ToLookup(group => group.ParentId);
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
			foreach (var child in children[group.Id])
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
		foreach (var element in elements)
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
