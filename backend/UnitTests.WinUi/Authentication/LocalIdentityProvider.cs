using System.Buffers.Text;
using System.Collections.Specialized;
using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Web;
using Microsoft.Identity.Client;
using Microsoft.Identity.Client.Extensibility;

namespace UnitTests.WinUi.Authentication;

/// <summary>
/// Supplies a local browser callback and synthetic responses to MSAL.
/// No request leaves the test process and no real credentials are used.
/// Interactive requests select the configured test Owner.
/// Refresh requests identify the account from the synthetic refresh credential.
/// Tenant and home IDs differ to expose accidental home-account matching.
/// A short token lifetime exercises MSAL refresh without a timed wait.
/// The same provider can serve multiple independent desktop client instances.
/// </summary>
internal sealed class LocalIdentityProvider : HttpMessageHandler, IMsalHttpClientFactory, ICustomWebUi
{
	public const string Tenant = "10000000-0000-0000-0000-000000000001";
	public const string Client = "20000000-0000-0000-0000-000000000002";
	public const string Scope = "api://30000000-0000-0000-0000-000000000003/Master.Access";
	public string Owner { get; set; } = Guid.NewGuid().ToString();
	public int Lifetime { get; set; } = 3600;
	public int Prompts { get; private set; }
	public int Refreshes { get; private set; }
	public bool RejectRefresh { get; set; }
	public bool Offline { get; set; }
	private readonly HttpClient _http;

	public LocalIdentityProvider()
	{
		_http = new HttpClient(this, false);
	}

	public HttpClient GetHttpClient() => _http;

	public Task<Uri> AcquireAuthorizationCodeAsync(
		Uri authorizationUri,
		Uri redirectUri,
		CancellationToken cancellationToken)
	{
		Prompts++;
		string? state = HttpUtility.ParseQueryString(authorizationUri.Query)["state"];
		return Task.FromResult(new Uri($"{redirectUri}?code=test-code&state={Uri.EscapeDataString(state!)}"));
	}

	protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
	{
		if (Offline)
		{
			throw new HttpRequestException("Simulated network outage.");
		}
		if (request.Method == HttpMethod.Get)
		{
			string authority = $"https://customers.ciamlogin.com/{Tenant}/oauth2/v2.0";
			return Reply(new
			{
				authorization_endpoint = authority + "/authorize",
				token_endpoint = authority + "/token",
				issuer = $"https://{Tenant}.ciamlogin.com/{Tenant}/v2.0"
			});
		}
		string body = await request.Content!.ReadAsStringAsync(cancellationToken);
		NameValueCollection form = HttpUtility.ParseQueryString(body);
		if (form["grant_type"] != "refresh_token")
		{
			return Tokens(Owner);
		}
		Refreshes++;
		if (RejectRefresh)
		{
			return new HttpResponseMessage(HttpStatusCode.BadRequest)
			{
				Content = JsonContent.Create(new { error = "invalid_grant", error_description = "Sign in again." })
			};
		}
		return Tokens(form["refresh_token"]!["refresh-".Length..]);
	}

	private HttpResponseMessage Tokens(string owner)
	{
		string home = (owner[0] == '9' ? "8" : "9") + owner[1..];
		string header = Encode(new { alg = "none", typ = "JWT" });
		string payload = Encode(new
		{
			aud = Client,
			tid = Tenant,
			oid = owner,
			sub = owner,
			preferred_username = owner + "@example.test",
			exp = DateTimeOffset.UtcNow.AddHours(1).ToUnixTimeSeconds()
		});
		return Reply(new
		{
			token_type = "Bearer",
			scope = Scope,
			access_token = $"access-{owner}-{Refreshes}",
			expires_in = Lifetime,
			refresh_token = $"refresh-{owner}",
			id_token = $"{header}.{payload}.test",
			client_info = Encode(new { uid = home, utid = Tenant })
		});
	}

	private static string Encode(object value) => Base64Url.EncodeToString(JsonSerializer.SerializeToUtf8Bytes(value));

	private static HttpResponseMessage Reply(object value) =>
		new(HttpStatusCode.OK) { Content = new StringContent(
			JsonSerializer.Serialize(value),
			Encoding.UTF8,
			"application/json") };

	protected override void Dispose(bool disposing)
	{
		if (disposing)
		{
			_http.Dispose();
		}
		base.Dispose(disposing);
	}
}
