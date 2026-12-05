using Reporting.Contracts.Services.Definition;

namespace Reporting.Contracts.Validation;

/// <summary>
/// Validates the business rules shared by report definition conversions.
/// Requires complete structural settings and classification selections.
/// Rejects invalid enums, explicit date ranges and conflicting overrides.
/// Missing catalog references alone do not invalidate a definition.
/// Validation does not clean or modify caller-owned selections.
/// Both conversion operations receive this dependency through injection.
/// Consumers may substitute the validator when isolating conversion behavior.
/// Persistence and catalog hierarchy checks remain outside this contract.
/// </summary>
public interface IReportDefinitionValidator
{
	public void Validate(ReportDefinitionInfo definition);
}
