using Synchronization.Contracts.Adapters.Authentication;

namespace Synchronization.Contracts.Adapters;

/// <summary>
/// Provides desktop account selection and authentication for the configured Master.
/// The adapter owns the protected account cache and credential renewal.
/// Setup selects an account explicitly before linking a Local.
/// A linked Local supplies its existing OwnerId for every cloud operation.
/// Only SignIn may start an interactive flow. Opening a Local requires no authentication.
/// MasterAdapter acquires credentials silently and sends them only to the configured Master.
/// Cancellation propagates as OperationCanceledException. Network failures remain separate from sign-in requirements.
/// No operation changes the Local link or discards pending synchronization work.
/// </summary>
public interface IAuthenticationAdapter
{
	/// <summary>
	/// Lists cached accounts for the configured identity provider without prompting or contacting the network.
	/// Setup can offer these accounts for selection. A cached entry does not guarantee a usable session.
	/// </summary>
	public Task<IReadOnlyList<AuthenticationAccountInfo>> GetAccounts(CancellationToken cancellationToken = default);

	/// <summary>
	/// Starts user-requested sign-in and returns the verified account. Pass null only for a new account selection.
	/// For a linked Local, require the original OwnerId and throw OwnerMismatchException on a different identity.
	/// </summary>
	public Task<AuthenticationAccountInfo> SignIn(string? expectedOwnerId, CancellationToken cancellationToken = default);

	/// <summary>
	/// Returns a nonempty access token without the Bearer prefix for MasterAdapter only. Never log the token.
	/// Renew silently for the exact Owner. Throw AuthenticationRequiredException when interaction is necessary,
	/// including after a Master address change. Throw OwnerMismatchException if the verified identity differs.
	/// </summary>
	public Task<string> AcquireAccessToken(string ownerId, CancellationToken cancellationToken = default);
}
