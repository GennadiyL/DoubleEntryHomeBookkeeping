using Microsoft.Identity.Client;
using Microsoft.Identity.Client.Extensions.Msal;
using Microsoft.Identity.Client.Extensibility;
using Security.Contracts.Authentication;

namespace Adapter.WinUi.Authentication;

/// <summary>
/// Uses a public MSAL client for interactive sign-in and silent Master access.
/// The External ID user flow handles email verification in the system browser.
/// One encrypted Windows cache holds all accounts for this installation and destination.
/// Account selection uses the configured tenant profile and its object ID.
/// A username is display text only. Silent acquisition requires exactly one match.
/// Each result must identify the requested tenant and Owner before credentials can leave the adapter.
/// MSAL owns expiry, refresh and cache updates. Only explicit sign-in can display UI.
/// The adapter never changes Local configuration or selects a replacement Owner.
/// </summary>
internal sealed class AuthenticationAdapter : IAuthenticationAdapter, IAccessTokenProvider
{
	private readonly AuthenticationSettings _settings;
	private readonly IPublicClientApplication _client;
	private readonly ICustomWebUi? _browser;
	private readonly Lazy<Task<MsalCacheHelper>> _cache;

	public AuthenticationAdapter(IAuthenticationSettingsLoader loader)
		: this(
			loader.Load(),
			null,
			null)
	{
	}

	internal AuthenticationAdapter(
		AuthenticationSettings settings,
		IPublicClientApplication? client,
		ICustomWebUi? browser)
	{
		_settings = settings;
		_client = client ?? PublicClientApplicationBuilder.Create(settings.ClientId)
			.WithAuthority(settings.Authority)
			.WithRedirectUri("http://localhost")
			.Build();
		_browser = browser;
		_cache = new Lazy<Task<MsalCacheHelper>>(() => RegisterCache(settings.CacheDirectory));
	}

	public async Task<IReadOnlyList<AuthenticationAccountInfo>> GetAccounts(CancellationToken cancellationToken = default)
	{
		IReadOnlyList<IAccount> accounts = await ReadAccounts(cancellationToken);
		return accounts.Select(Describe)
			.OfType<AuthenticationAccountInfo>()
			.GroupBy(account => account.OwnerId, StringComparer.Ordinal)
			.Where(group => group.Count() == 1)
			.Select(group => group.Single())
			.ToArray();
	}

	public async Task<AuthenticationAccountInfo> SignIn(string? expectedOwnerId, CancellationToken cancellationToken = default)
	{
		if (expectedOwnerId is not null)
		{
			ArgumentException.ThrowIfNullOrWhiteSpace(expectedOwnerId);
		}
		cancellationToken.ThrowIfCancellationRequested();
		await _cache.Value.WaitAsync(cancellationToken);
		AcquireTokenInteractiveParameterBuilder request = _client.AcquireTokenInteractive([_settings.Scope])
			.WithPrompt(Prompt.SelectAccount);
		request = _browser is null ? request.WithUseEmbeddedWebView(false) : request.WithCustomWebUi(_browser);
		try
		{
			AuthenticationResult result = await request.ExecuteAsync(cancellationToken);
			return Verify(result, expectedOwnerId);
		}
		catch (MsalClientException error) when (error.ErrorCode == MsalError.AuthenticationCanceledError)
		{
			throw new OperationCanceledException(
				"Sign-in was cancelled.",
				error,
				cancellationToken);
		}
	}

	public async Task<string> AcquireAccessToken(string ownerId, CancellationToken cancellationToken = default)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(ownerId);
		IReadOnlyList<IAccount> accounts = await ReadAccounts(cancellationToken);
		IAccount[] matches = accounts.Where(account => Describe(account)?.OwnerId == ownerId).Take(2).ToArray();
		if (matches.Length != 1)
		{
			throw new AuthenticationRequiredException("Sign in with the original Owner account.");
		}
		try
		{
			AuthenticationResult result = await _client.AcquireTokenSilent([_settings.Scope], matches[0])
				.ExecuteAsync(cancellationToken);
			Verify(result, ownerId);
			return result.AccessToken;
		}
		catch (MsalUiRequiredException error)
		{
			throw new AuthenticationRequiredException("Sign in again to continue.", error);
		}
	}

	private async Task<MsalCacheHelper> RegisterCache(string directory)
	{
		Directory.CreateDirectory(directory);
		StorageCreationProperties storage = new StorageCreationPropertiesBuilder("accounts.cache", directory).Build();
		MsalCacheHelper helper = await MsalCacheHelper.CreateAsync(storage).ConfigureAwait(false);
		helper.VerifyPersistence();
		helper.RegisterCache(_client.UserTokenCache);
		return helper;
	}

	private async Task<IReadOnlyList<IAccount>> ReadAccounts(CancellationToken cancellationToken)
	{
		cancellationToken.ThrowIfCancellationRequested();
		await _cache.Value.WaitAsync(cancellationToken).ConfigureAwait(false);
		IEnumerable<IAccount> accounts = await _client.GetAccountsAsync().WaitAsync(cancellationToken).ConfigureAwait(false);
		return accounts.ToArray();
	}

	private AuthenticationAccountInfo? Describe(IAccount account)
	{
		TenantProfile[] profiles = account.GetTenantProfiles()
			.Where(profile => string.Equals(profile.TenantId, _settings.TenantId, StringComparison.OrdinalIgnoreCase))
			.Take(2)
			.ToArray();
		if (profiles.Length != 1 || !Guid.TryParse(profiles[0].Oid, out Guid oid) || oid == Guid.Empty)
		{
			return null;
		}
		return new AuthenticationAccountInfo { OwnerId = oid.ToString("D"), Username = account.Username };
	}

	private AuthenticationAccountInfo Verify(AuthenticationResult result, string? expectedOwnerId)
	{
		AuthenticationAccountInfo? account = result.Account is null ? null : Describe(result.Account);
		if (account is null ||
			!string.Equals(result.TenantId, _settings.TenantId, StringComparison.OrdinalIgnoreCase) ||
			(expectedOwnerId is not null && account.OwnerId != expectedOwnerId))
		{
			throw new OwnerMismatchException("The signed-in account does not match the required tenant and Owner.");
		}
		if (string.IsNullOrWhiteSpace(result.AccessToken))
		{
			throw new AuthenticationRequiredException("The identity provider returned no access token.");
		}
		return account;
	}
}
