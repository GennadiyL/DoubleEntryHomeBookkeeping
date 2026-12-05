using System.Text.Json;

namespace Shared.Contracts;

public interface IJsonService
{
	/// <summary>
	/// Serializes a value using supplied options unchanged, or factory defaults when options are null.
	/// </summary>
	public string Serialize<T>(T obj, JsonSerializerOptions? options = null) where T : class;
	/// <summary>
	/// Deserializes a value using supplied options unchanged, or factory defaults when options are null.
	/// </summary>
	public T? Deserialize<T>(string s, JsonSerializerOptions? options = null) where T : class;
}
