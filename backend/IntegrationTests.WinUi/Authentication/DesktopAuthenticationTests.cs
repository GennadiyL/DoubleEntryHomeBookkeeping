using Adapter.WinUi;
using Adapter.WinUi.Authentication;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Identity.Client;
using Microsoft.Identity.Client.Extensions.Msal;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using NUnit.Framework;
using Security.Contracts.Authentication;

namespace IntegrationTests.WinUi.Authentication;

/// <summary>
/// Exercises the real External ID desktop application with the Windows adapter.
/// Run SignInAccount twice in separate processes with two distinct test accounts.
/// VerifyTwoOwners then checks persisted profiles, silent switching and an actual network refresh.
/// VerifyCacheLoss uses a temporary copy and never deletes the original encrypted cache.
/// The test executable has its own installation path and therefore its own MSAL cache.
/// Only SignInAccount opens the system browser. All tests require explicit selection.
/// The user enters email and OTP directly in the browser.
/// No token, email address or account identifier is written to test output.
/// </summary>
[TestFixture(Category = "Remote")]
[NonParallelizable]
public sealed class DesktopAuthenticationTests
{
	[Test, Explicit("Requires a test account and Email OTP in the system browser.")]
	[CancelAfter(300_000)]
	public async Task SignInAccount(CancellationToken cancellationToken)
	{
		using ServiceProvider host = CreateHost();
		IAuthenticationAdapter adapter = host.GetRequiredService<IAuthenticationAdapter>();
		IReadOnlyList<AuthenticationAccountInfo> before = await adapter.GetAccounts(cancellationToken);
		TestContext.Progress.WriteLine($"Accounts before sign-in: {before.Count}");
		AuthenticationAccountInfo account = await adapter.SignIn(null, cancellationToken);
		Assert.That(before.Any(item => item.OwnerKey == account.OwnerKey), Is.False, "Select a different test account.");
		IReadOnlyList<AuthenticationAccountInfo> after = await adapter.GetAccounts(cancellationToken);
		Assert.That(after.Count, Is.EqualTo(before.Count + 1));
		Assert.That(after.Any(item => item.OwnerKey == account.OwnerKey), Is.True);
		MasterTokenValidator validator = await Validator(Settings(host), cancellationToken);
		IAccessTokenProvider tokens = host.GetRequiredService<IAccessTokenProvider>();
		await validator.Verify(await tokens.AcquireAccessToken(account.OwnerKey, cancellationToken), account.OwnerKey);
		TestContext.Progress.WriteLine($"Verified cached accounts after sign-in: {after.Count}");
	}

	[Test, Explicit("Requires two previously signed-in Owners and a network connection.")]
	[CancelAfter(120_000)]
	public async Task VerifyTwoOwners(CancellationToken cancellationToken)
	{
		using ServiceProvider host = CreateHost();
		IAuthenticationAdapter adapter = host.GetRequiredService<IAuthenticationAdapter>();
		IReadOnlyList<AuthenticationAccountInfo> accounts = await adapter.GetAccounts(cancellationToken);
		Assert.That(accounts.Count, Is.EqualTo(2), "Run SignInAccount for each of two distinct test accounts.");
		AuthenticationSettings settings = Settings(host);
		MasterTokenValidator validator = await Validator(settings, cancellationToken);
		IAccessTokenProvider tokens = host.GetRequiredService<IAccessTokenProvider>();
		foreach (string owner in new[] { accounts[0].OwnerKey, accounts[1].OwnerKey, accounts[0].OwnerKey })
		{
			await validator.Verify(await tokens.AcquireAccessToken(owner, cancellationToken), owner);
		}
		await RefreshBoth(
			settings,
			accounts,
			validator,
			cancellationToken);
		foreach (AuthenticationAccountInfo account in accounts)
		{
			await validator.Verify(await tokens.AcquireAccessToken(account.OwnerKey, cancellationToken), account.OwnerKey);
		}
	}

	[Test, Explicit("Checks missing credentials in an isolated temporary directory.")]
	[CancelAfter(60_000)]
	public async Task VerifyCacheLoss(CancellationToken cancellationToken)
	{
		using ServiceProvider host = CreateHost();
		AuthenticationSettings original = Settings(host);
		DirectoryInfo temporary = Directory.CreateTempSubdirectory("dehb-remote-auth-");
		try
		{
			AuthenticationSettingsLoader loader = new(host.GetRequiredService<IConfiguration>());
			AuthenticationSettings isolated = loader.Load(AppContext.BaseDirectory, temporary.FullName);
			await CheckMissingCache(
				original,
				isolated,
				cancellationToken);
		}
		finally
		{
			temporary.Delete(true);
		}
	}

	private static async Task CheckMissingCache(
		AuthenticationSettings original,
		AuthenticationSettings isolated,
		CancellationToken cancellationToken)
	{
		Directory.CreateDirectory(isolated.CacheDirectory);
		string source = Path.Combine(original.CacheDirectory, "accounts.cache");
		string copy = Path.Combine(isolated.CacheDirectory, "accounts.cache");
		string owner = Guid.NewGuid().ToString("D");
		if (File.Exists(source))
		{
			File.Copy(source, copy);
			IReadOnlyList<AuthenticationAccountInfo> accounts = await NewClient(isolated).GetAccounts(cancellationToken);
			Assert.That(accounts, Is.Not.Empty);
			owner = accounts[0].OwnerKey;
			TestContext.Progress.WriteLine($"Accounts recovered from test cache copy: {accounts.Count}");
			File.Delete(copy);
		}
		AuthenticationAdapter empty = NewClient(isolated);
		Assert.That(await empty.GetAccounts(cancellationToken), Is.Empty);
		Assert.ThrowsAsync<AuthenticationRequiredException>(() => empty.AcquireAccessToken(owner, cancellationToken));
	}

	private static AuthenticationAdapter NewClient(AuthenticationSettings settings) =>
		new(
			settings,
			null,
			null);

	private static ServiceProvider CreateHost()
	{
		IConfiguration configuration = new ConfigurationBuilder().SetBasePath(AppContext.BaseDirectory)
			.AddJsonFile("appsettings.json")
			.Build();
		ServiceCollection services = new();
		services.AddSingleton(configuration);
		services.AddAdapterWinUiModule();
		return services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
	}

	private static AuthenticationSettings Settings(IServiceProvider host) =>
		host.GetRequiredService<IAuthenticationSettingsLoader>().Load();

	private static async Task<MasterTokenValidator> Validator(AuthenticationSettings settings, CancellationToken token)
	{
		OpenIdConnectConfiguration metadata = await OpenIdConnectConfigurationRetriever.GetAsync(
			$"{settings.Authority}/v2.0/.well-known/openid-configuration", token);
		return new MasterTokenValidator(settings, metadata);
	}

	private static async Task RefreshBoth(
		AuthenticationSettings settings,
		IReadOnlyList<AuthenticationAccountInfo> owners,
		MasterTokenValidator validator,
		CancellationToken token)
	{
		IPublicClientApplication client = PublicClientApplicationBuilder.Create(settings.ClientId)
			.WithAuthority(settings.Authority)
			.WithRedirectUri("http://localhost")
			.Build();
		StorageCreationProperties storage = new StorageCreationPropertiesBuilder("accounts.cache", settings.CacheDirectory).Build();
		MsalCacheHelper cache = await MsalCacheHelper.CreateAsync(storage);
		cache.VerifyPersistence();
		cache.RegisterCache(client.UserTokenCache);
		try
		{
			IAccount[] accounts = (await client.GetAccountsAsync().WaitAsync(token)).ToArray();
			foreach (AuthenticationAccountInfo owner in owners)
			{
				IAccount account = accounts.Single(item => item.GetTenantProfiles().Any(profile =>
					profile.TenantId == settings.TenantId && profile.Oid == owner.OwnerKey));
				bool homeMatches = account.HomeAccountId?.ObjectId == owner.OwnerKey;
				TestContext.Progress.WriteLine($"Home object matches tenant profile: {homeMatches}");
				AuthenticationResult result = await client.AcquireTokenSilent([settings.Scope], account)
					.WithForceRefresh(true)
					.ExecuteAsync(token);
				Assert.That(result.AuthenticationResultMetadata.TokenSource, Is.EqualTo(TokenSource.IdentityProvider));
				await validator.Verify(result.AccessToken, owner.OwnerKey);
			}
		}
		finally
		{
			cache.UnregisterCache(client.UserTokenCache);
		}
	}
}
