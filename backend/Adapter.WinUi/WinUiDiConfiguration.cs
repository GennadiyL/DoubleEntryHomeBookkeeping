using Adapter.WinUi.Authentication;
using Microsoft.Extensions.DependencyInjection;
using Security.Contracts.Authentication;

namespace Adapter.WinUi;

/// <summary>
/// Registers desktop authentication for the Windows host.
/// Both contracts resolve to one adapter and one MSAL client for the application lifetime.
/// Setup uses the account selection interface for interactive operations.
/// The Master transport obtains silent credentials through the token provider.
/// The client is built on demand so offline startup never requires cloud configuration.
/// Registration does not read the cache, contact Entra or open a browser.
/// The selected Master transport remains a separate host decision.
/// </summary>
public static class WinUiDiConfiguration
{
	public static void AddAdapterWinUiModule(this IServiceCollection services)
	{
		services.AddSingleton<IAuthenticationSettingsLoader, AuthenticationSettingsLoader>();
		services.AddSingleton<AuthenticationAdapter>();
		services.AddSingleton<IAuthenticationAdapter>(provider => provider.GetRequiredService<AuthenticationAdapter>());
		services.AddSingleton<IAccessTokenProvider>(provider => provider.GetRequiredService<AuthenticationAdapter>());
	}
}
