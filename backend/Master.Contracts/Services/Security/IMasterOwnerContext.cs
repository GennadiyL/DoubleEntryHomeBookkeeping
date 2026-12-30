namespace Master.Contracts.Services.Security;

/// <summary>Provides the canonical owner key of the authenticated caller for this scope.</summary>
public interface IMasterOwnerContext
{
	/// <summary>Verifies the expected Owner against the caller's identity without switching accounts.</summary>
	public Task<bool> Authenticate(string expectedOwnerKey, CancellationToken cancellationToken = default);

	public string GetOwnerKey();
}
