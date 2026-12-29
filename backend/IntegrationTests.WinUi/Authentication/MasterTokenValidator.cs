using System.Security.Claims;
using Adapter.WinUi.Authentication;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;
using NUnit.Framework;

namespace IntegrationTests.WinUi.Authentication;

/// <summary>
/// Checks live Master API credentials independently of desktop account selection.
/// The expected issuer and API audience follow the deployed Master validation rules.
/// Signing keys come from the configured External ID discovery endpoint.
/// Claims are inspected only after token validation succeeds.
/// Each request must identify the expected tenant, client, Owner and delegated permission.
/// Tests only report failed checks and never serialize credentials or principal details.
/// No Master dataset is opened or modified.
/// </summary>
internal sealed class MasterTokenValidator
{
	private readonly AuthenticationSettings _settings;
	private readonly OpenIdConnectConfiguration _metadata;

	public MasterTokenValidator(AuthenticationSettings settings, OpenIdConnectConfiguration metadata)
	{
		_settings = settings;
		_metadata = metadata;
	}

	public async Task Verify(string accessToken, string ownerKey)
	{
		Uri scope = new(_settings.Scope);
		TokenValidationParameters validation = new()
		{
			ValidIssuer = $"https://{_settings.TenantId}.ciamlogin.com/{_settings.TenantId}/v2.0",
			ValidAudience = scope.Host,
			ValidateIssuerSigningKey = true,
			ValidateLifetime = true,
			IssuerSigningKeys = _metadata.SigningKeys,
			ValidAlgorithms = [SecurityAlgorithms.RsaSha256],
			IgnoreTrailingSlashWhenValidatingAudience = false,
			ClockSkew = TimeSpan.Zero
		};
		TokenValidationResult result = await new JsonWebTokenHandler().ValidateTokenAsync(accessToken, validation);
		Assert.That(result.IsValid, Is.True, "Master access token validation failed.");
		ClaimsIdentity identity = result.ClaimsIdentity;
		Assert.That(identity.FindFirst("tid")?.Value == _settings.TenantId, Is.True, "Unexpected tenant.");
		Assert.That(identity.FindFirst("azp")?.Value == _settings.ClientId, Is.True, "Unexpected client.");
		Assert.That(identity.FindFirst("ver")?.Value, Is.EqualTo("2.0"));
		Assert.That(identity.FindFirst("oid")?.Value == ownerKey, Is.True, "Unexpected Owner.");
		Assert.That(identity.FindFirst("scp")?.Value.Split(' '), Does.Contain(scope.AbsolutePath.TrimStart('/')));
	}
}
