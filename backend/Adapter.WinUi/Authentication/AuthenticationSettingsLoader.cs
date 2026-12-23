using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Configuration;

namespace Adapter.WinUi.Authentication;

/// <summary>
/// Loads public desktop authentication settings when the host resolves the adapter.
/// Validates the External ID registration, API scope and Master destination.
/// Each installation and destination receives a separate cache directory.
/// The directory name depends on the configuration and contains no credentials.
/// No account or dataset identifier participates in the cache path.
/// The loader performs no file access and makes no network requests.
/// The MSAL persistence helper applies Windows user protection when opening the cache.
/// </summary>
internal sealed class AuthenticationSettingsLoader : IAuthenticationSettingsLoader
{
	private readonly IConfiguration _configuration;

	public AuthenticationSettingsLoader(IConfiguration configuration)
	{
		_configuration = configuration;
	}

	public AuthenticationSettings Load()
	{
		string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
		return Load(AppContext.BaseDirectory, localAppData);
	}

	internal AuthenticationSettings Load(string installationPath, string localAppData)
	{
		string tenantId = ReadId("Entra:TenantId");
		string clientId = ReadId("Entra:DesktopClientId");
		string authority = ReadAuthority(tenantId);
		string scope = ReadScope();
		string address = ReadAddress();
		return new AuthenticationSettings
		{
			TenantId = tenantId,
			ClientId = clientId,
			Authority = authority,
			Scope = scope,
			CacheDirectory = BuildCacheDirectory(
				installationPath,
				localAppData,
				$"{address}\n{authority}\n{clientId}\n{scope}")
		};
	}

	private string ReadAuthority(string tenantId)
	{
		string? host = _configuration["Entra:AuthorityHost"];
		if (string.IsNullOrEmpty(host) ||
			Uri.CheckHostName(host) != UriHostNameType.Dns ||
			!host.EndsWith(".ciamlogin.com", StringComparison.OrdinalIgnoreCase))
		{
			throw new InvalidOperationException("Invalid Entra:AuthorityHost.");
		}
		return $"https://{host.ToLowerInvariant()}/{tenantId}";
	}

	private string ReadScope()
	{
		string? value = _configuration["Entra:Scope"];
		if (!Uri.TryCreate(value, UriKind.Absolute, out Uri? scope) ||
			scope.Scheme != "api" ||
			string.IsNullOrEmpty(scope.Host) ||
			scope.AbsolutePath.Length < 2 ||
			value.Any(char.IsWhiteSpace))
		{
			throw new InvalidOperationException("Invalid Entra:Scope.");
		}
		return value;
	}

	private static string BuildCacheDirectory(
		string installationPath,
		string localAppData,
		string destination)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(localAppData);
		string location = Path.TrimEndingDirectorySeparator(Path.GetFullPath(installationPath)).ToUpperInvariant();
		string partition = $"{location}\n{destination}";
		string name = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(partition)));
		return Path.Combine(
			localAppData,
			"DoubleEntryHomeBookkeeping",
			"Authentication",
			name);
	}

	private string ReadAddress()
	{
		string? value = _configuration["Master:Address"];
		if (!Uri.TryCreate(value, UriKind.Absolute, out Uri? address) ||
			(address.Scheme != Uri.UriSchemeHttps && !(address.Scheme == Uri.UriSchemeHttp && address.IsLoopback)) ||
			!string.IsNullOrEmpty(address.UserInfo) ||
			!string.IsNullOrEmpty(address.Query) ||
			!string.IsNullOrEmpty(address.Fragment))
		{
			throw new InvalidOperationException("Invalid Master:Address.");
		}
		return address.AbsoluteUri;
	}

	private string ReadId(string name)
	{
		if (!Guid.TryParseExact(_configuration[name], "D", out Guid id) || id == Guid.Empty)
		{
			throw new InvalidOperationException($"Invalid {name}.");
		}
		return id.ToString("D");
	}
}
