using Reporting.Contracts.Validation;
using Business.Models.Enums;
using Reporting.Contracts.Exceptions;
using Reporting.Contracts.Services.Definition;

namespace Reporting.Impl.Validation;

/// <summary>
/// Validates the common invariants of report definitions.
/// Injected into both conversion operations and replaceable through its public contract.
/// Requires metadata and all three classification selections.
/// Rejects unknown enum values and reversed explicit date ranges.
/// Rejects conflicting inclusion and exclusion instructions.
/// Missing catalog identities are not checked by this structural validation.
/// Performs no reads, writes or mutations of the supplied definition.
/// Catalog cleanup remains specific to conversion from a definition.
/// </summary>
internal sealed class ReportDefinitionValidator : IReportDefinitionValidator
{
	public void Validate(ReportDefinitionInfo definition)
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
			if (selection.All && (!selection.IncludeUnassigned || selection.ExcludedGroupIds.Count != 0 || selection.ExcludedElementIds.Count != 0))
			{
				throw new InvalidReportDefinitionException("All must include Unassigned and cannot contain exclusions.");
			}
		}
	}

}
