namespace DataAccess.Contracts;

/// <summary>Persists the last successfully opened Local for this installation.</summary>
public interface ILocalSettings
{
	public string? GetCurrentKey();
	public void SetCurrentKey(string key);
}
