namespace Master.Azure.Authentication;

/// <summary>
/// Identifies the Entra user for one authorized Master HTTP request.
/// The worker attaches this feature to the current HttpContext after validation.
/// Tenant and object IDs together identify the external account.
/// A server-side lookup can use this pair to resolve the internal OwnerId.
/// No email, client-provided owner ID or raw credential is carried here.
/// Ownership and subscription checks remain separate application decisions.
/// </summary>
internal sealed class MasterCaller
{
	public MasterCaller(Guid tenantId, Guid objectId)
	{
		TenantId = tenantId;
		ObjectId = objectId;
	}

	public Guid TenantId { get; }
	public Guid ObjectId { get; }
}
