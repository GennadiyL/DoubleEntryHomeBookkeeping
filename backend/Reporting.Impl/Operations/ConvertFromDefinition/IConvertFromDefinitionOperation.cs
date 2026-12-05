using Reporting.Contracts.Services.Definition;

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
internal interface IConvertFromDefinitionOperation
{
	public Task<string> ConvertFromDefinition(
		ReportDefinitionInfo definition,
		bool cleanupSelections,
		CancellationToken cancellationToken = default);
}
