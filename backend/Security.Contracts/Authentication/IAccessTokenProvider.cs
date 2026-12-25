namespace Security.Contracts.Authentication;

/// <summary>
/// Supplies access tokens to the Master transport for the configured Master address.
/// The transport requests a token for the selected Owner before each protected operation.
/// The provider owns cache lookup and silent renewal across requests.
/// It never opens a browser or falls back to another cached account.
/// Only an explicit SignIn through IAuthenticationAdapter may start interactive authentication.
/// The transport keeps tokens out of application results, logs and Local databases.
/// Cancellation propagates as OperationCanceledException.
/// Connection failures alone do not invalidate the account or require sign-in.
/// </summary>
public interface IAccessTokenProvider
{
	/// <summary>
	/// Returns a nonempty access token without the Bearer prefix for MasterAdapter only. Never log the token.
	/// Renew silently for the exact Owner. Throw AuthenticationRequiredException when interaction is necessary,
	/// including after a Master address change. Throw OwnerMismatchException if the verified identity differs.
	/// </summary>
	public Task<string> AcquireAccessToken(string ownerKey, CancellationToken cancellationToken = default);
}
