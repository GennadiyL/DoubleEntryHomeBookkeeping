using System.Text.Json;
using Shared.Contracts;
using Shared.Contracts.Json;

namespace Shared.Impl.Services;

/// <summary>
/// Serializes and deserializes values through the shared JSON contract.
/// Missing options are created by JsonSerializerOptionsFactory.
/// Supplied options are used directly without adding converters.
/// Callers control naming, enum representation and decimal rounding.
/// Default calls retain the shared formatting policy.
/// Reusing caller options does not accumulate converter instances.
/// Serializer failures propagate without replacing the input data.
/// Business-specific validation and mapping remain outside this service.
/// </summary>
internal class JsonService : IJsonService
{
	public string Serialize<T>(T obj, JsonSerializerOptions? options = null) where T : class
	{
		options ??= JsonSerializerOptionsFactory.Create();
		return JsonSerializer.Serialize(obj, options);
	}

	public T? Deserialize<T>(string json, JsonSerializerOptions? options = null) where T : class
	{
		options ??= JsonSerializerOptionsFactory.Create();
		return JsonSerializer.Deserialize<T>(json, options);
	}
}
