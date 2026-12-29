namespace Master.Contracts.Services.Security;

/// <summary>Provides the canonical owner key of the authenticated caller for this scope.</summary>
public interface IMasterOwnerContext
{
	public string GetOwnerKey();
}
