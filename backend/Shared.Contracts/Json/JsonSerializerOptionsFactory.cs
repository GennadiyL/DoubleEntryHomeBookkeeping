using System.Text.Json;
using System.Text.Json.Serialization;

namespace Shared.Contracts.Json;

/// <summary>
/// Creates independent serializer options from explicit formatting choices.
/// Defaults preserve the shared camel-case and indented JSON policy.
/// Enum string encoding and decimal rounding can be disabled independently.
/// Without the enum converter the serializer uses numeric enum values.
/// Decimal precision and rounding apply only when its converter is enabled.
/// Collection population and null handling remain caller-configurable.
/// Every call creates new options and converter instances.
/// Supplied options are never augmented by the JSON service.
/// </summary>
public static class JsonSerializerOptionsFactory
{
	public static JsonSerializerOptions Create(
		bool isWriteIndented = true,
		bool isPropertyNameCaseInsensitive = true,
		bool isCamelCase = true,
		JsonIgnoreCondition defaultIgnoreCondition = JsonIgnoreCondition.Never,
		JsonObjectCreationHandling preferredObjectCreationHandling = JsonObjectCreationHandling.Populate,
		bool isEnumConvertToString = true,
		bool isUseDecimalConverter = true,
		int decimalPlaces = 4,
		MidpointRounding roundingMode = MidpointRounding.ToEven)
	{
		JsonSerializerOptions options = new()
		{
			WriteIndented = isWriteIndented,
			PropertyNameCaseInsensitive = isPropertyNameCaseInsensitive,
			PropertyNamingPolicy = isCamelCase ? JsonNamingPolicy.CamelCase : null,
			DefaultIgnoreCondition = defaultIgnoreCondition,
			PreferredObjectCreationHandling = preferredObjectCreationHandling
		};
		if (isEnumConvertToString)
		{
			options.Converters.Add(new JsonStringEnumConverter());
		}
		if (isUseDecimalConverter)
		{
			if (decimalPlaces < 0 || decimalPlaces > 28)
			{
				throw new ArgumentOutOfRangeException(nameof(decimalPlaces));
			}
			if (!Enum.IsDefined(roundingMode))
			{
				throw new ArgumentOutOfRangeException(nameof(roundingMode));
			}
			options.Converters.Add(new JsonDecimalFormatConverter(decimalPlaces, roundingMode));
		}
		return options;
	}
}
