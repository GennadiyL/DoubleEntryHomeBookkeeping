using System.Text.Json;
using System.Text.Json.Serialization;

namespace Shared.Contracts.Json;

/// <summary>
/// Applies optional decimal rounding to JSON numeric values.
/// The options factory creates it only when decimal conversion is requested.
/// Precision and rounding mode are fixed for the converter instance.
/// Write rounds decimal values before emitting a JSON number.
/// Read preserves the decimal value represented by the JSON number.
/// Other numeric types retain their standard serializer behavior.
/// The implementation remains internal to Shared.Contracts.
/// Callers configure it through JsonSerializerOptionsFactory.
/// </summary>
internal sealed class JsonDecimalFormatConverter : JsonConverter<decimal>
{
	private readonly int _decimalPlaces;
	private readonly MidpointRounding _roundingMode;

	public JsonDecimalFormatConverter(int decimalPlaces, MidpointRounding roundingMode)
	{
		_decimalPlaces = decimalPlaces;
		_roundingMode = roundingMode;
	}

	public override decimal Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
		reader.GetDecimal();

	public override void Write(Utf8JsonWriter writer, decimal value, JsonSerializerOptions options) =>
		writer.WriteNumberValue(Math.Round(value, _decimalPlaces, _roundingMode));
}
