namespace Security.Contracts.Authentication;

/// <summary>
/// Describes one account available to Setup or returned by sign-in.
/// OwnerKey is the nonempty identity within the configured provider and tenant.
/// It selects the account for a linked Local across sessions.
/// The server independently determines ownership from the authenticated request.
/// Username is optional display text and may differ from the verified email.
/// A missing or changed username has no effect on account selection.
/// The account carries no credentials or provider-specific cache objects.
/// </summary>
public sealed record AuthenticationAccountInfo
{
	public required string OwnerKey { get; init; }
	public string? Username { get; init; }
}
