using Master.Contracts.Services.Security;

namespace Dehb.WebApi;

/// <summary>
/// Selects a simulated Owner for the loopback Postman host.
/// A fixed default allows the same account to be used across requests and restarts.
/// The optional X-Owner-Key header selects a different test account.
/// The in-process Master adapter resolves the same identity in nested scopes.
/// The canonical key also identifies the local Owner lock.
/// This host uses local SQLite databases and local file storage only.
/// The test header provides no authentication for cloud endpoints.
/// </summary>
internal sealed class PostmanOwnerContext : IMasterOwnerContext
{
	private const string DefaultOwner = "11111111-1111-4111-8111-111111111111";
	private readonly string _ownerKey;

	public PostmanOwnerContext(IHttpContextAccessor accessor)
	{
		string? value = accessor.HttpContext?.Request.Headers["X-Owner-Key"].FirstOrDefault();
		if (!Guid.TryParseExact(value ?? DefaultOwner, "D", out Guid key) || key == Guid.Empty)
		{
			throw new BadHttpRequestException("X-Owner-Key must be a nonempty GUID.");
		}
		_ownerKey = key.ToString("D");
	}

	public Task<bool> Authenticate(string expectedOwnerKey, CancellationToken cancellationToken = default)
	{
		cancellationToken.ThrowIfCancellationRequested();
		return Task.FromResult(_ownerKey == expectedOwnerKey);
	}

	public string GetOwnerKey() => _ownerKey;
}
