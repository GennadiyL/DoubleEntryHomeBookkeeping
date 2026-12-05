using Business.Core.Entities;

namespace Reporting.Contracts.Exceptions;

/// <summary>
/// Signals invalid report settings or conflicting selection instructions.
/// Identifies a domain validation failure before serialization or persistence.
/// Callers may present its message in the report editor.
/// Missing catalog references alone are not invalid selections.
/// Cleanup removes obsolete references when explicitly requested.
/// Invalid hierarchy data also prevents a reliable cleanup result.
/// The exception carries no persistent state or recovery behavior.
/// Business catalog persistence remains separate from definition validation.
/// </summary>
public class InvalidReportDefinitionException : BaseException
{
	public InvalidReportDefinitionException(string message) : base(message)
	{
	}
}
