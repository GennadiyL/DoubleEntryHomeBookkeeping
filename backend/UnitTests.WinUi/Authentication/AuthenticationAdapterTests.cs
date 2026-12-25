using System.Security.Cryptography;
using System.Text;
using Adapter.WinUi;
using Adapter.WinUi.Authentication;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Identity.Client;
using NUnit.Framework;
using Security.Contracts.Authentication;

namespace UnitTests.WinUi.Authentication;

/// <summary>
/// Exercises the Windows adapter with MSAL and real encrypted persistence.
/// Each test uses a private directory and a simulated identity provider.
/// A fresh application instance verifies that cache state survives client recreation.
/// Distinct Owners must never receive each other's access tokens.
/// Only explicit sign-in may invoke the browser.
/// Configuration and cancellation checks run without a network or desktop session.
/// The test fixture never reads the application's own credential cache.
/// </summary>
[TestFixture(Category = "Local")]
public sealed class AuthenticationAdapterTests : IDisposable
{
	private string _root = null!;
	private LocalIdentityProvider _provider = null!;
	private const string Address = "https://master.example.test/";

	[SetUp]
	public void SetUp()
	{
		_root = Directory.CreateTempSubdirectory("dehb-msal-").FullName;
		_provider = new LocalIdentityProvider();
	}

	[TearDown]
	public void TearDown()
	{
		Dispose();
		Directory.Delete(_root, true);
	}

	public void Dispose() => _provider?.Dispose();

	[Test]
	public void BothContractsResolveTheSameAdapter()
	{
		ServiceCollection services = new();
		services.AddSingleton(Configuration(Address));
		services.AddAdapterWinUiModule();
		using ServiceProvider provider = services.BuildServiceProvider();
		AuthenticationAdapter adapter = provider.GetRequiredService<AuthenticationAdapter>();
		Assert.That(provider.GetRequiredService<IAuthenticationAdapter>(), Is.SameAs(adapter));
		Assert.That(provider.GetRequiredService<IAccessTokenProvider>(), Is.SameAs(adapter));
	}

	[Test]
	public async Task EncryptedCachePreservesTwoOwnersAcrossClients()
	{
		AuthenticationAdapter client = Create(Address);
		string first = _provider.Owner;
		Assert.That((await client.SignIn(null)).OwnerKey, Is.EqualTo(first));
		string second = Guid.NewGuid().ToString();
		_provider.Owner = second;
		await client.SignIn(second);
		string file = Directory.GetFiles(
			_root,
			"accounts.cache",
			SearchOption.AllDirectories).Single();
		byte[] bytes = File.ReadAllBytes(file);
		byte[] plaintext = ProtectedData.Unprotect(
			bytes,
			null,
			DataProtectionScope.CurrentUser);
		Assert.That(Encoding.UTF8.GetString(plaintext), Does.Contain(first).And.Contain(second));
		Assert.That(Encoding.UTF8.GetString(bytes), Does.Not.Contain(first).And.Not.Contain(second));
		AuthenticationAdapter reopened = Create(Address);
		_provider.Offline = true;
		Assert.That((await reopened.GetAccounts()).Select(item => item.OwnerKey), Is.EquivalentTo(new[] { first, second }));
		foreach (string owner in new[] { first, second, first })
		{
			Assert.That(await reopened.AcquireAccessToken(owner), Is.EqualTo($"access-{owner}-0"));
		}
		Assert.That(_provider.Prompts, Is.EqualTo(2));
		Assert.That(_provider.Refreshes, Is.Zero);
	}

	[Test]
	public async Task ExpiringTokenRenewsSilentlyForOriginalOwner()
	{
		_provider.Lifetime = 1;
		string owner = (await Create(Address).SignIn(null)).OwnerKey;
		_provider.Lifetime = 3600;
		_provider.Owner = Guid.NewGuid().ToString();
		Assert.That(await Create(Address).AcquireAccessToken(owner), Is.EqualTo($"access-{owner}-1"));
		Assert.That(_provider.Prompts, Is.EqualTo(1));
		Assert.That(_provider.Refreshes, Is.EqualTo(1));
	}

	[Test]
	public async Task RejectedRefreshRequiresExplicitSignIn()
	{
		_provider.Lifetime = 1;
		AuthenticationAdapter client = Create(Address);
		string owner = (await client.SignIn(null)).OwnerKey;
		_provider.RejectRefresh = true;
		Assert.ThrowsAsync<AuthenticationRequiredException>(() => client.AcquireAccessToken(owner));
		Assert.That(_provider.Prompts, Is.EqualTo(1));
	}

	[Test]
	public async Task OriginalOwnerRequiredAfterAddressChangeOrAccountMismatch()
	{
		AuthenticationAdapter client = Create(Address);
		string owner = (await client.SignIn(null)).OwnerKey;
		_provider.Owner = Guid.NewGuid().ToString();
		Assert.ThrowsAsync<AuthenticationRequiredException>(() => client.AcquireAccessToken(_provider.Owner));
		Assert.ThrowsAsync<OwnerMismatchException>(() => client.SignIn(owner));
		Assert.ThrowsAsync<AuthenticationRequiredException>(() =>
			Create("https://other.example.test/").AcquireAccessToken(owner));
		Assert.That(await client.AcquireAccessToken(owner), Is.EqualTo($"access-{owner}-0"));
		Assert.That(_provider.Prompts, Is.EqualTo(2));
	}

	[Test]
	public void CancellationNeverStartsSignIn()
	{
		AuthenticationAdapter client = Create(Address);
		CancellationToken cancelled = new(true);
		Assert.CatchAsync<OperationCanceledException>(() => client.SignIn(null, cancelled));
		Assert.CatchAsync<OperationCanceledException>(() => client.AcquireAccessToken(_provider.Owner, cancelled));
		Assert.CatchAsync<OperationCanceledException>(() => client.GetAccounts(cancelled));
		Assert.That(_provider.Prompts, Is.Zero);
	}

	[TestCase(true)]
	[TestCase(false)]
	public async Task MissingOrDamagedCacheRequiresExplicitRecovery(bool damaged)
	{
		string owner = (await Create(Address).SignIn(null)).OwnerKey;
		string file = Directory.GetFiles(
			_root,
			"accounts.cache",
			SearchOption.AllDirectories).Single();
		if (damaged)
		{
			await File.WriteAllTextAsync(file, "damaged");
		}
		else
		{
			File.Delete(file);
		}
		AuthenticationAdapter client = Create(Address);
		Assert.ThrowsAsync<AuthenticationRequiredException>(() => client.AcquireAccessToken(owner));
		Assert.That(_provider.Prompts, Is.EqualTo(1));
		Assert.That((await client.SignIn(owner)).OwnerKey, Is.EqualTo(owner));
		Assert.That(await Create(Address).AcquireAccessToken(owner), Is.EqualTo($"access-{owner}-0"));
	}

	[Test]
	public async Task OfflineRefreshDoesNotStartSignInOrDiscardOwner()
	{
		_provider.Lifetime = 1;
		string owner = (await Create(Address).SignIn(null)).OwnerKey;
		_provider.Offline = true;
		AuthenticationAdapter client = Create(Address);
		Assert.CatchAsync<HttpRequestException>(() => client.AcquireAccessToken(owner));
		Assert.That((await client.GetAccounts()).Single().OwnerKey, Is.EqualTo(owner));
		Assert.That(_provider.Prompts, Is.EqualTo(1));
	}

	[TestCase("http://master.example.test/")]
	[TestCase("https://user@master.example.test/")]
	[TestCase("https://master.example.test/?a=b")]
	[TestCase("")]
	public void UnsafeMasterAddressesAreRejected(string address)
	{
		Assert.Throws<InvalidOperationException>(() => Create(address));
	}

	private AuthenticationAdapter Create(string address)
	{
		AuthenticationSettingsLoader loader = new(Configuration(address));
		AuthenticationSettings settings = loader.Load(AppContext.BaseDirectory, _root);
		IPublicClientApplication client = PublicClientApplicationBuilder.Create(settings.ClientId)
			.WithAuthority(settings.Authority)
			.WithRedirectUri("http://localhost")
			.WithHttpClientFactory(_provider)
			.WithInstanceDiscovery(false)
			.Build();
		return new AuthenticationAdapter(
			settings,
			client,
			_provider);
	}

	private static IConfiguration Configuration(string address) =>
		new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
		{
			["Master:Address"] = address,
			["Entra:AuthorityHost"] = "customers.ciamlogin.com",
			["Entra:TenantId"] = LocalIdentityProvider.Tenant,
			["Entra:DesktopClientId"] = LocalIdentityProvider.Client,
			["Entra:Scope"] = LocalIdentityProvider.Scope
		}).Build();
}
