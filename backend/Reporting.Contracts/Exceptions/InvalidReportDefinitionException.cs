using Business.Core.Entities;

namespace Reporting.Contracts.Exceptions;

/// <summary>
/// Signals malformed report Json, invalid settings or conflicting selections.
/// Identifies a conversion or validation failure before persistence.
/// Callers may present its message in the report editor.
/// Missing catalog references alone are not invalid selections.
/// Cleanup removes obsolete references when explicitly requested.
/// Invalid hierarchy data also prevents a reliable cleanup result.
/// An inner exception preserves serializer diagnostics when available.
/// Business catalog persistence remains separate from definition validation.
/// </summary>
public class InvalidReportDefinitionException : BaseException
{
	public InvalidReportDefinitionException(string message) : this(message, null)
	{
	}

	public InvalidReportDefinitionException(string message, Exception? innerException) : base(message, innerException)
	{
	}
}
