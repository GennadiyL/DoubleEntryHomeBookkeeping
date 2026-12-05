using System.Text.Json;
using Reporting.Contracts.Exceptions;
using Reporting.Contracts.Services.Definition;
using Reporting.Contracts.Validation;
using Shared.Contracts;
using Shared.Contracts.Json;

namespace Reporting.Impl.Operations.ConvertToDefinition;

/// <summary>
/// Converts saved Json into a validated report definition.
/// Preserves selection identities without normalization or catalog reads.
/// Uses numeric enums and populates get-only selection collections.
/// Applies common structural and settings validation.
/// Reports malformed Json as a domain error retaining its cause.
/// Cancellation remains distinct from invalid input.
/// Returns an independent deserialized object for editor or Run use.
/// Does not modify saved reports or synchronization state.
/// </summary>
internal sealed class ConvertToDefinitionOperation : IConvertToDefinitionOperation
{
	private readonly ISharedContext _sharedContext;
	private readonly IReportDefinitionValidator _validator;

	public ConvertToDefinitionOperation(ISharedContext sharedContext, IReportDefinitionValidator validator)
	{
		_sharedContext = sharedContext;
		_validator = validator;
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
		_validator.Validate(definition);
		return Task.FromResult(definition);
	}

}
