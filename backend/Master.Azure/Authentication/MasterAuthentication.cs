using System.Security.Claims;
using Master.Contracts.Services.Security;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.IdentityModel.Tokens;

namespace Master.Azure.Authentication;

/// <summary>
/// Protects every HTTP trigger after the Functions ASP.NET Core bridge creates HttpContext.
/// The bearer handler discovers signing keys from the configured External ID tenant.
/// Only the incoming bearer token can establish a caller, even when Easy Auth is disabled.
/// The API audience and desktop client identify different app registrations.
/// The worker requires delegated Master access before calling any function.
/// Rejected requests never reach storage or expose token validation details.
/// </summary>
internal static class MasterAuthentication
{
	private const string RequiredScope = "Master.Access";

	public static void UseMasterAuthentication(this FunctionsApplicationBuilder builder)
	{
		builder.Services.AddMasterAuthentication(builder.Configuration);
		builder.UseWhen(
			context => context.FunctionDefinition.InputBindings.Values.Any(binding =>
				string.Equals(binding.Type, "httpTrigger", StringComparison.OrdinalIgnoreCase)),
			async (context, next) =>
			{
				HttpContext http = context.GetHttpContext() ?? throw new InvalidOperationException("Missing HTTP context.");
				AzureMasterOwnerContext ownerContext = context.InstanceServices.GetRequiredService<AzureMasterOwnerContext>();
				int status = await AuthorizeAsync(http, ownerContext);
				if (status != StatusCodes.Status200OK)
				{
					context.GetInvocationResult().Value = Results.StatusCode(status);
					return;
				}

				await next();
			});
	}

	internal static void AddMasterAuthentication(this IServiceCollection services, IConfiguration configuration)
	{
		Guid tenant = RequiredId(configuration, "Entra:TenantId");
		Guid audience = RequiredId(configuration, "Entra:ApiClientId");
		Guid desktop = RequiredId(configuration, "Entra:DesktopClientId");
		string issuer = $"https://{tenant:D}.ciamlogin.com/{tenant:D}/v2.0";
		services.AddScoped<AzureMasterOwnerContext>();
		services.AddScoped<IMasterOwnerContext>(provider => provider.GetRequiredService<AzureMasterOwnerContext>());
		services.AddAuthentication().AddJwtBearer(options =>
		{
			options.Authority = issuer;
			options.MapInboundClaims = false;
			options.IncludeErrorDetails = false;
			options.TokenValidationParameters = new TokenValidationParameters
			{
				ValidIssuer = issuer,
				ValidAudience = audience.ToString("D"),
				IgnoreTrailingSlashWhenValidatingAudience = false,
				ValidateIssuerSigningKey = true,
				ValidateLifetime = true,
				ClockSkew = TimeSpan.Zero,
				ValidAlgorithms = [SecurityAlgorithms.RsaSha256]
			};
			options.Events.OnTokenValidated = context =>
			{
				ClaimsPrincipal principal = context.Principal!;
				if (ReadId(principal, "tid") != tenant ||
					ReadId(principal, "oid") == Guid.Empty ||
					principal.FindFirstValue("ver") != "2.0")
				{
					context.Fail("Invalid Master identity.");
				}

				return Task.CompletedTask;
			};
		});
		services.AddAuthorizationBuilder().AddPolicy(RequiredScope, policy => policy
			.RequireAuthenticatedUser()
			.RequireAssertion(context => ReadId(context.User, "azp") == desktop &&
				context.User.FindAll("scp").Any(claim => claim.Value.Split(' ').Contains(RequiredScope))));
	}

	internal static async Task<int> AuthorizeAsync(HttpContext http, AzureMasterOwnerContext ownerContext)
	{
		AuthenticateResult result = await http.AuthenticateAsync(JwtBearerDefaults.AuthenticationScheme);
		if (!result.Succeeded)
		{
			http.Response.Headers.WWWAuthenticate = JwtBearerDefaults.AuthenticationScheme;
			return StatusCodes.Status401Unauthorized;
		}

		ClaimsPrincipal principal = result.Principal;
		IAuthorizationService authorization = http.RequestServices.GetRequiredService<IAuthorizationService>();
		if (!(await authorization.AuthorizeAsync(principal, RequiredScope)).Succeeded)
		{
			return StatusCodes.Status403Forbidden;
		}

		http.User = principal;
		ownerContext.Initialize(ReadId(principal, "tid"), ReadId(principal, "oid"));
		http.Features.Set(ownerContext);
		return StatusCodes.Status200OK;
	}

	private static Guid ReadId(ClaimsPrincipal principal, string claim)
	{
		return Guid.TryParseExact(principal.FindFirstValue(claim), "D", out Guid id) ? id : Guid.Empty;
	}

	private static Guid RequiredId(IConfiguration configuration, string key)
	{
		if (!Guid.TryParseExact(configuration[key], "D", out Guid id) || id == Guid.Empty)
		{
			throw new InvalidOperationException($"Missing or invalid {key}.");
		}

		return id;
	}
}
