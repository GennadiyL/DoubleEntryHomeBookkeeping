namespace Adapter.WinUi.Authentication;

/// <summary>
/// Supplies validated authentication settings for the Windows host.
/// The loader resolves installation and user-specific storage locations.
/// Implementations resolve the configured identity provider and Master destination.
/// Loading requires no account, network connection or existing cache.
/// </summary>
internal interface IAuthenticationSettingsLoader
{
	/// <summary>
	/// Builds the settings used to initialize the authentication adapter and isolate its cache.
	/// </summary>
	public AuthenticationSettings Load();
}
