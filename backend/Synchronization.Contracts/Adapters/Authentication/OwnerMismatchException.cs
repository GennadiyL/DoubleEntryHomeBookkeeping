using Business.Core.Entities;

namespace Synchronization.Contracts.Adapters.Authentication;

/// <summary>
/// Signals that the authenticated account differs from the Owner requested by a linked Local.
/// The adapter must reject the result before exposing a token or completing sign-in.
/// The caller must preserve the existing link, registration and pending work.
/// A matching username or email cannot override the identity mismatch.
/// Recovery requires the original Owner to sign in explicitly.
/// Other cached accounts remain available for their own Locals.
/// Server-side authorization of the requested Master remains independent.
/// Messages must exclude tokens and credentials.
/// </summary>
public sealed class OwnerMismatchException : BaseException
{
	public OwnerMismatchException(string message) : this(message, null)
	{
	}

	public OwnerMismatchException(string message, Exception? innerException) : base(message, innerException)
	{
	}
}
