namespace DataAccess.Contracts;

/// <summary>Discovers installed Locals and resolves Local and Candidate files.</summary>
public interface IDatabaseFiles
{
	public IEnumerable<string> GetLocalKeys();
	public string GetLocalPath(string? key);
	public string GetCandidatePath(string? key);
}
