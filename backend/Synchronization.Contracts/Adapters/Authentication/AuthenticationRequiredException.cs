using Business.Core.Entities;

namespace Synchronization.Contracts.Adapters.Authentication;

/// <summary>
/// Signals that the requested Owner needs an explicit sign-in before a cloud operation can proceed.
/// Silent acquisition cannot select another account or start an interactive flow.
/// A missing or ambiguous cached account can require this outcome.
/// A network outage alone does not require the user to sign in again.
/// The caller may offer SignIn and retry with the original Owner after success.
/// Pending changes and registration survive the interruption.
/// Cancellation follows the standard cancellation contract.
/// Messages must exclude tokens and credentials.
/// </summary>
public sealed class AuthenticationRequiredException : BaseException
{
	public AuthenticationRequiredException(string message) : this(message, null)
	{
	}

	public AuthenticationRequiredException(string message, Exception? innerException) : base(message, innerException)
	{
	}
}
