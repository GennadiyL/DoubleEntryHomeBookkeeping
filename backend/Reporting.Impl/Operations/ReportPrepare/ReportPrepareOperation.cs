using Business.Models.Entities.Reporting;
using Reporting.Impl.Operations.ReportSelection;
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
	private readonly IUnitOfWorkFactory _unitOfWorkFactory;
	private readonly IConvertToDefinitionOperation _convert;
	private readonly IReportSelectionOperation _selection;

	public ReportPrepareOperation(
		ISharedContext sharedContext,
		IUnitOfWorkFactory unitOfWorkFactory,
		IConvertToDefinitionOperation convert,
		IReportSelectionOperation selection)
	{
		_sharedContext = sharedContext;
		_unitOfWorkFactory = unitOfWorkFactory;
		_convert = convert;
		_selection = selection;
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
		Report? report = await _unitOfWorkFactory.CreateLocal().ReportRepo.GetById(command.ReportId, cancellationToken);
		if (report is null || report.DeleteRevision.HasValue)
		{
			throw new ElementNotFoundException("The report does not exist or is deleted.");
		}
		ReportDefinitionInfo definition = await _convert.ConvertToDefinition(report.Json, cancellationToken);
		ReportPreparationInfo result = new() { EffectiveFrom = command.From, EffectiveTo = to };
		List<Guid?>? categories = _selection.Select(
			definition.Category,
			await _unitOfWorkFactory.CreateLocal().CategoryGroupRepo.GetHierarchy(cancellationToken),
			await _unitOfWorkFactory.CreateLocal().CategoryRepo.GetGroupAssignments(cancellationToken),
			cancellationToken);
		List<Guid?>? correspondents = _selection.Select(
			definition.Correspondent,
			await _unitOfWorkFactory.CreateLocal().CorrespondentGroupRepo.GetHierarchy(cancellationToken),
			await _unitOfWorkFactory.CreateLocal().CorrespondentRepo.GetGroupAssignments(cancellationToken),
			cancellationToken);
		List<Guid?>? projects = _selection.Select(
			definition.Project,
			await _unitOfWorkFactory.CreateLocal().ProjectGroupRepo.GetHierarchy(cancellationToken),
			await _unitOfWorkFactory.CreateLocal().ProjectRepo.GetGroupAssignments(cancellationToken),
			cancellationToken);
		if (categories?.Count == 0 || correspondents?.Count == 0 || projects?.Count == 0)
		{
			result.NoMatchingData = true;
			result.Warnings.Add("No matching data: a classification filter selects no elements or unassigned accounts.");
			return result;
		}
		List<Guid> accounts = await _unitOfWorkFactory.CreateLocal().AccountRepo.GetIdsByClassifications(
			categories,
			correspondents,
			projects,
			cancellationToken);
		DateTime? first = accounts.Count == 0 ? null : await _unitOfWorkFactory.CreateLocal().TransactionEntryRepo.GetFirstConfirmedDate(accounts, cancellationToken);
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

}
