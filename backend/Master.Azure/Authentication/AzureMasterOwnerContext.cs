using Master.Contracts.Services.Security;

namespace Master.Azure.Authentication;

/// <summary>
/// Holds the verified Entra caller for one Functions invocation.
/// The worker initializes this instance only after token and scope validation.
/// The HTTP feature and Master services share the same scoped instance.
/// The configured tenant bounds the canonical object ID used as OwnerKey.
/// Neither request headers nor payload fields can select another Owner.
/// Comparing an expected key never establishes or changes the caller.
/// An uninitialized invocation cannot access the Master registry.
/// </summary>
internal sealed class AzureMasterOwnerContext : IMasterOwnerContext
{
	public Guid TenantId { get; private set; }
	public Guid ObjectId { get; private set; }

	internal void Initialize(Guid tenantId, Guid objectId)
	{
		if (ObjectId != Guid.Empty || tenantId == Guid.Empty || objectId == Guid.Empty)
		{
			throw new InvalidOperationException("Invalid Master caller initialization.");
		}
		TenantId = tenantId;
		ObjectId = objectId;
	}

	public string GetOwnerKey() => ObjectId == Guid.Empty
		? throw new InvalidOperationException("Missing authenticated Master caller.")
		: ObjectId.ToString("D");

	public Task<bool> Authenticate(string expectedOwnerKey, CancellationToken cancellationToken = default)
	{
		cancellationToken.ThrowIfCancellationRequested();
		return Task.FromResult(ObjectId != Guid.Empty && expectedOwnerKey == GetOwnerKey());
	}
}
