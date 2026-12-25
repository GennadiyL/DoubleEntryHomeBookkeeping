namespace Security.Contracts.Authentication;

/// <summary>
/// Provides account selection and authentication for the configured Master.
/// The adapter owns the protected account cache and credential renewal.
/// Setup selects an account explicitly before linking a Local.
/// A linked Local supplies its existing OwnerKey for every cloud operation.
/// Only SignIn may start an interactive flow. Opening a Local requires no authentication.
/// IAccessTokenProvider handles silent token acquisition separately for MasterAdapter.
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
	/// For a linked Local, require the original OwnerKey and throw OwnerMismatchException on a different identity.
	/// </summary>
	public Task<AuthenticationAccountInfo> SignIn(string? expectedOwnerKey, CancellationToken cancellationToken = default);
}
