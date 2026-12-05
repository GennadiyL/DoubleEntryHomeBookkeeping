using System.Text.Json;
using Business.Models.Enums;
using DataAccess.Contracts;
using Reporting.Contracts.Exceptions;
using Reporting.Contracts.Services;
using Reporting.Contracts.Services.Calculation;
using Reporting.Contracts.Services.Definition;
using Reporting.Contracts.Services.Preparation;
using Reporting.Contracts.Services.Reports;
using Reporting.Impl.Operations.ReportCleanup;
using Reporting.Impl.Operations.ReportCsv;
using Shared.Contracts.Json;
using Shared.Contracts;

namespace Reporting.Impl.Services;

/// <summary>
/// Handles report definition conversion independently of catalog persistence.
/// Validates structure, settings and explicit selection conflicts.
/// Delegates optional selection normalization to the cleanup operation.
/// Serializes with numeric enums and preserved nullable date intent.
/// Cleanup never mutates the editor definition supplied by the caller.
/// Deserialization and serialization without cleanup perform no catalog reads.
/// Remaining handling operations await their separate implementation steps.
/// No method in this implementation writes saved reports or tracking data.
/// </summary>
internal sealed class ReportHandlingService : IReportHandlingService
{
	private readonly ISharedContext _sharedContext;
	private readonly IReportCleanupOperation _cleanup;
	private readonly IReportCsvOperation _csvOperation;

	public ReportHandlingService(
		ISharedContext sharedContext,
		IAppUnitOfWork unitOfWork,
		IReportCleanupOperation cleanup,
		IReportCsvOperation csvOperation)
	{
		_sharedContext = sharedContext;
		_cleanup = cleanup;
		_csvOperation = csvOperation;
	}

	public async Task<string> ConvertFromDefinition(ReportDefinitionInfo definition, bool cleanupSelections, CancellationToken cancellationToken = default)
	{
		cancellationToken.ThrowIfCancellationRequested();
		Validate(definition);
		ReportDefinitionInfo prepared = cleanupSelections
			? await _cleanup.Cleanup(definition, cancellationToken)
			: definition;
		cancellationToken.ThrowIfCancellationRequested();
		JsonSerializerOptions options = JsonSerializerOptionsFactory.Create(
			isWriteIndented: false,
			isPropertyNameCaseInsensitive: false,
			isCamelCase: false,
			isEnumConvertToString: false);
		return _sharedContext.JsonService.Serialize(prepared, options);
	}

	private static void Validate(ReportDefinitionInfo definition)
	{
		if (definition?.MetadataInfo is not { } metadata)
		{
			throw new InvalidReportDefinitionException("A report definition and metadata are required.");
		}
		if (metadata.Type == ReportType.Undefined || !Enum.IsDefined(metadata.Type) ||
			metadata.Grouping == ReportGrouping.Undefined || !Enum.IsDefined(metadata.Grouping) ||
			metadata.Period == ReportPeriod.Undefined || !Enum.IsDefined(metadata.Period))
		{
			throw new InvalidReportDefinitionException("Valid report type, grouping and period values are required.");
		}
		if (metadata.From.HasValue && metadata.To.HasValue && metadata.From > metadata.To)
		{
			throw new InvalidReportDefinitionException("The report start date must not follow its end date.");
		}
		foreach (ReportSelectionInfo? selection in new[] { definition.Category, definition.Correspondent, definition.Project })
		{
			if (selection is null)
			{
				throw new InvalidReportDefinitionException("All three classification selections are required.");
			}
			if (selection.IncludedGroupIds.Intersect(selection.ExcludedGroupIds).Any() ||
				selection.IncludedElementIds.Intersect(selection.ExcludedElementIds).Any())
			{
				throw new InvalidReportDefinitionException("A classification identity cannot be both included and excluded.");
			}
		}
	}

	public Task<ReportDefinitionInfo> ConvertToDefinition(string json, CancellationToken cancellationToken = default)
	{
		cancellationToken.ThrowIfCancellationRequested();
		if (string.IsNullOrWhiteSpace(json))
		{
			throw new InvalidReportDefinitionException("Report Json must not be empty.");
		}
		JsonSerializerOptions options = JsonSerializerOptionsFactory.Create(
			isWriteIndented: false,
			isPropertyNameCaseInsensitive: false,
			isCamelCase: false,
			isEnumConvertToString: false);
		ReportDefinitionInfo? definition;
		try
		{
			definition = _sharedContext.JsonService.Deserialize<ReportDefinitionInfo>(json, options);
		}
		catch (JsonException exception)
		{
			throw new InvalidReportDefinitionException("Report Json is malformed or does not match the report definition format.", exception);
		}
		cancellationToken.ThrowIfCancellationRequested();
		if (definition is null)
		{
			throw new InvalidReportDefinitionException("Report Json must contain a definition rather than null.");
		}
		Validate(definition);
		return Task.FromResult(definition);
	}

	public Task<ReportPreparationInfo> Prepare(ReportRunInput command, CancellationToken cancellationToken = default) =>
		throw new NotImplementedException();

	public Task<ReportCalculationInfo> Calculate(ReportRunInput command, CancellationToken cancellationToken = default) =>
		throw new NotImplementedException();

	public Task<Stream> SaveCsv(ReportCalculationInfo calculation, CancellationToken cancellationToken = default) =>
		_csvOperation.SaveCsv(calculation, cancellationToken);
}
