using Business.Core.Entities;

namespace Exchange.Models.Databases;

/// <summary>
/// Carries a Master domain failure across the service boundary.
/// The failure code drives caller recovery.
/// The message describes the failed operation.
/// The optional cause preserves the original error.
/// Remote adapters reconstruct the domain outcome from its code.
/// Clients distinguish confirmed removal from temporary loss of access.
/// The caller retains pending edits on failure.
/// Transport faults use the adapter exception.
/// </summary>
public sealed class MasterOperationException : BaseException
{
	public MasterFailure Failure { get; }

	public MasterOperationException(MasterFailure failure, string message)
		: this(failure, message, null)
	{
	}

	public MasterOperationException(MasterFailure failure, string message, Exception? innerException)
		: base(message, innerException)
	{
		Failure = failure;
	}
}
