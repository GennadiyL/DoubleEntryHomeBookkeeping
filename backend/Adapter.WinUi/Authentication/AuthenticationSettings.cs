namespace Adapter.WinUi.Authentication;

/// <summary>
/// Holds the validated Windows authentication settings for one application lifetime.
/// TenantId identifies the directory used for account selection.
/// ClientId and Authority identify the desktop registration and sign-in endpoint.
/// Scope identifies the delegated permission for the Master API.
/// CacheDirectory is the resolved path for this installation and destination.
/// The settings contain no credentials or account-specific data.
/// AuthenticationSettingsLoader supplies all values before the adapter is created.
/// </summary>
internal sealed class AuthenticationSettings
{
	public required string TenantId { get; init; }
	public required string ClientId { get; init; }
	public required string Authority { get; init; }
	public required string Scope { get; init; }
	public required string CacheDirectory { get; init; }
}
