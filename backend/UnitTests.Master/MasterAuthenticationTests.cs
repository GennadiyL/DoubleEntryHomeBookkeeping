using System.Security.Cryptography;
using Master.Azure.Authentication;
using Master.Contracts.Services.Security;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;
using NUnit.Framework;

namespace UnitTests.Master;

/// <summary>
/// Exercises the worker's bearer handler and authorization policy without Azure.
/// An ephemeral signing key replaces the tenant's published key set.
/// Each request uses a fresh service scope and the production authentication scheme.
/// The tests vary one credential or claim at a time to distinguish 401 from 403.
/// Even a well-formed forwarded principal cannot establish identity by itself.
/// Successful requests expose the validated external identity to the handler.
/// </summary>
[TestFixture(Category = "Local")]
internal sealed class MasterAuthenticationTests
{
	private readonly Guid _tenant = Guid.NewGuid();
	private readonly Guid _user = Guid.NewGuid();
	private readonly Guid _api = Guid.NewGuid();
	private readonly Guid _desktop = Guid.NewGuid();
	private RSA _rsa = null!;
	private RsaSecurityKey _key = null!;
	private ServiceProvider _provider = null!;
	private IServiceScope _scope = null!;
	private DefaultHttpContext _http = null!;
	private AzureMasterOwnerContext _ownerContext = null!;
	private string Issuer => $"https://{_tenant:D}.ciamlogin.com/{_tenant:D}/v2.0";

	[OneTimeSetUp]
	public void Configure()
	{
		_rsa = RSA.Create(2048);
		_key = new RsaSecurityKey(_rsa) { KeyId = "local" };
		OpenIdConnectConfiguration metadata = new() { Issuer = Issuer };
		metadata.SigningKeys.Add(_key);
		ServiceCollection services = new();
		services.AddLogging();
		services.AddMasterAuthentication(Configuration());
		services.PostConfigure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, options =>
		{
			options.ConfigurationManager = new StaticConfigurationManager<OpenIdConnectConfiguration>(metadata);
		});
		_provider = services.BuildServiceProvider(true);
	}

	private IConfigurationRoot Configuration()
	{
		IConfigurationRoot configuration = new ConfigurationBuilder().AddInMemoryCollection().Build();
		configuration["Entra:TenantId"] = _tenant.ToString();
		configuration["Entra:ApiClientId"] = _api.ToString();
		configuration["Entra:DesktopClientId"] = _desktop.ToString();
		return configuration;
	}

	[SetUp]
	public void CreateRequest()
	{
		_scope = _provider.CreateScope();
		_ownerContext = _scope.ServiceProvider.GetRequiredService<AzureMasterOwnerContext>();
		_http = new DefaultHttpContext { RequestServices = _scope.ServiceProvider };
	}

	[TearDown]
	public void DisposeRequest() => _scope.Dispose();

	[OneTimeTearDown]
	public void DisposeServices()
	{
		_provider.Dispose();
		_rsa.Dispose();
	}

	[TestCase("Entra:TenantId")]
	[TestCase("Entra:ApiClientId")]
	[TestCase("Entra:DesktopClientId")]
	public void MissingConfigurationStopsRegistration(string key)
	{
		IConfigurationRoot configuration = Configuration();
		configuration[key] = null;
		Assert.Throws<InvalidOperationException>(() => new ServiceCollection().AddMasterAuthentication(configuration));
	}

	[Test]
	public async Task ValidTokenExposesOnlyTheVerifiedCaller()
	{
		_http.Request.Headers["X-Owner-Key"] = Guid.NewGuid().ToString();
		_http.Request.Headers.Authorization = "Bearer " + Token(string.Empty, string.Empty);
		_http.Request.Headers["X-MS-CLIENT-PRINCIPAL-ID"] = Guid.NewGuid().ToString();
		Assert.That(await MasterAuthentication.AuthorizeAsync(_http, _ownerContext), Is.EqualTo(200));
		AzureMasterOwnerContext ownerContext = _http.Features.Get<AzureMasterOwnerContext>()!;
		Assert.That(ownerContext.TenantId, Is.EqualTo(_tenant));
		Assert.That(ownerContext.ObjectId, Is.EqualTo(_user));
		IMasterOwnerContext owner = _scope.ServiceProvider.GetRequiredService<IMasterOwnerContext>();
		Assert.That(owner, Is.SameAs(ownerContext));
		Assert.That(await owner.Authenticate(_user.ToString("D")), Is.True);
		Assert.That(await owner.Authenticate(Guid.NewGuid().ToString()), Is.False);
		Assert.That(owner.GetOwnerKey(), Is.EqualTo(_user.ToString("D")));
		Assert.Throws<InvalidOperationException>(() => _ownerContext.Initialize(_tenant, Guid.NewGuid()));

		using IServiceScope other = _provider.CreateScope();
		IMasterOwnerContext next = other.ServiceProvider.GetRequiredService<IMasterOwnerContext>();
		Assert.That(await next.Authenticate(_user.ToString()), Is.False);
		Assert.Throws<InvalidOperationException>(() => next.GetOwnerKey());
	}

	[TestCase("")]
	[TestCase("Bearer malformed")]
	public async Task RejectsUnverifiedHeaders(string authorization)
	{
		_http.Request.Headers.Authorization = authorization;
		_http.Request.Headers["X-MS-CLIENT-PRINCIPAL"] = "e30=";
		_http.Request.Headers["X-MS-CLIENT-PRINCIPAL-ID"] = _user.ToString();
		_http.Request.Headers["x-functions-key"] = "local";
		Assert.That(await MasterAuthentication.AuthorizeAsync(_http, _ownerContext), Is.EqualTo(401));
		Assert.That(_http.Response.Headers.WWWAuthenticate.ToString(), Is.EqualTo("Bearer"));
		Assert.That(_http.Features.Get<AzureMasterOwnerContext>(), Is.Null);
		Assert.Throws<InvalidOperationException>(() => _ownerContext.GetOwnerKey());
	}

	[TestCase("iss", "https://other.invalid", 401)]
	[TestCase("aud", "another-api", 401)]
	[TestCase("exp", "expired", 401)]
	[TestCase("signature", "other", 401)]
	[TestCase("tid", "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa", 401)]
	[TestCase("tid", null, 401)]
	[TestCase("oid", null, 401)]
	[TestCase("oid", "invalid", 401)]
	[TestCase("oid", "00000000-0000-0000-0000-000000000000", 401)]
	[TestCase("ver", "1.0", 401)]
	[TestCase("azp", "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb", 403)]
	[TestCase("azp", null, 403)]
	[TestCase("scp", null, 403)]
	[TestCase("scp", "Master.Access.Other", 403)]
	[TestCase("scp", "master.access", 403)]
	public async Task RejectsInvalidTokensAndInsufficientPermissions(
		string field,
		string? value,
		int expected)
	{
		_http.Request.Headers.Authorization = "Bearer " + Token(field, value);
		Assert.That(await MasterAuthentication.AuthorizeAsync(_http, _ownerContext), Is.EqualTo(expected));
		Assert.That(_http.Features.Get<AzureMasterOwnerContext>(), Is.Null);
		Assert.Throws<InvalidOperationException>(() => _ownerContext.GetOwnerKey());
	}

	private string Token(string field, string? value)
	{
		Dictionary<string, object> claims = new()
		{
			["tid"] = _tenant.ToString(),
			["oid"] = _user.ToString(),
			["azp"] = _desktop.ToString(),
			["scp"] = "Other.Read Master.Access Other.Write",
			["ver"] = "2.0"
		};
		if (value == null)
		{
			claims.Remove(field);
		}
		else if (claims.ContainsKey(field))
		{
			claims[field] = value;
		}

		using RSA? other = field == "signature" ? RSA.Create(2048) : null;
		RsaSecurityKey key = other == null ? _key : new RsaSecurityKey(other) { KeyId = _key.KeyId };
		DateTime now = DateTime.UtcNow;
		return new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
		{
			Issuer = field == "iss" ? value : Issuer,
			Audience = field == "aud" ? value : _api.ToString(),
			Claims = claims,
			NotBefore = now.AddMinutes(-10),
			Expires = field == "exp" ? now.AddMinutes(-1) : now.AddMinutes(5),
			SigningCredentials = new SigningCredentials(key, SecurityAlgorithms.RsaSha256)
		});
	}
}
