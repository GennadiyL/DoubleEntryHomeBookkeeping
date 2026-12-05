using Reporting.Contracts.Services.Definition;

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
internal interface IConvertToDefinitionOperation
{
	public Task<ReportDefinitionInfo> ConvertToDefinition(string json, CancellationToken cancellationToken = default);
}
