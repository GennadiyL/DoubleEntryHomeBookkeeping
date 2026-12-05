using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using Shared.Contracts;
using Shared.Contracts.Json;
using Shared.Impl;

namespace UnitTests.Shared.Json;

/// <summary>
/// Verifies configurable options and shared JSON service behavior.
/// Resolves the real serializer through production composition.
/// Checks legacy defaults for names, enum strings and decimal precision.
/// Exercises opt-out flags and alternate rounding modes.
/// Confirms supplied options retain their converter collection.
/// Reuses serializer-frozen options across reads and writes.
/// Factory calls remain independent from one another.
/// No database or external resource is required.
/// </summary>
[TestFixture(Category = "Local")]
public sealed class JsonSerializerOptionsFactoryTests
{
	private ServiceProvider _provider = null!;
	private IJsonService _service = null!;

	[SetUp]
	public void SetUp()
	{
		ServiceCollection services = new();
		services.AddSharedModule();
		_provider = services.BuildServiceProvider();
		_service = _provider.GetRequiredService<IJsonService>();
	}

	[TearDown]
	public void TearDown() => _provider.Dispose();

	[Test]
	public void Defaults_PreserveExistingJsonPolicy()
	{
		JsonSerializerOptions options = JsonSerializerOptionsFactory.Create();
		Assert.That(options.PropertyNameCaseInsensitive, Is.True);
		Assert.That(options.PreferredObjectCreationHandling, Is.EqualTo(JsonObjectCreationHandling.Populate));
		Assert.That(options.DefaultIgnoreCondition, Is.EqualTo(JsonIgnoreCondition.Never));
		string json = _service.Serialize(new { Day = DayOfWeek.Monday, Amount = 1.23456m, Empty = (string?)null });
		using JsonDocument document = JsonDocument.Parse(json);
		Assert.That(document.RootElement.GetProperty("day").GetString(), Is.EqualTo("Monday"));
		Assert.That(document.RootElement.GetProperty("amount").GetDecimal(), Is.EqualTo(1.2346m));
		Assert.That(document.RootElement.GetProperty("empty").ValueKind, Is.EqualTo(JsonValueKind.Null));
		Assert.That(json, Does.Contain("\n"));
		Assert.That(_service.Deserialize<Dictionary<string, DayOfWeek>>("{\"day\":\"Monday\"}")!["day"], Is.EqualTo(DayOfWeek.Monday));
	}

	[Test]
	public void DisabledConverters_UseNumericEnumsAndFullDecimalPrecision()
	{
		JsonSerializerOptions options = JsonSerializerOptionsFactory.Create(
			isWriteIndented: false, isPropertyNameCaseInsensitive: false, isCamelCase: false,
			isEnumConvertToString: false, isUseDecimalConverter: false);
		Assert.That(options.Converters, Is.Empty);
		string json = _service.Serialize(new { Day = DayOfWeek.Monday, Amount = 1.234567m }, options);
		Assert.That(json, Is.EqualTo("{\"Day\":1,\"Amount\":1.234567}"));
		Assert.That(_service.Deserialize<Dictionary<string, decimal>>("{\"Amount\":1.234567}", options)!["Amount"], Is.EqualTo(1.234567m));
		Assert.That(options.Converters, Is.Empty);
	}

	[Test]
	public void SuppliedOptions_AreNotAugmentedAndCanBeReused()
	{
		JsonSerializerOptions options = new();
		for (int index = 0; index < 2; index++)
		{
			Assert.That(_service.Serialize(new { Day = DayOfWeek.Monday }, options), Is.EqualTo("{\"Day\":1}"));
			Assert.That(_service.Deserialize<Dictionary<string, DayOfWeek>>("{\"Day\":1}", options)!["Day"], Is.EqualTo(DayOfWeek.Monday));
		}
		Assert.That(options.Converters, Is.Empty);
	}

	[TestCase(MidpointRounding.ToEven, "1.22")]
	[TestCase(MidpointRounding.AwayFromZero, "1.23")]
	public void DecimalSettings_ApplyRequestedPrecision(MidpointRounding mode, string expected)
	{
		JsonSerializerOptions options = JsonSerializerOptionsFactory.Create(isWriteIndented: false, decimalPlaces: 2, roundingMode: mode);
		Assert.That(_service.Serialize(new { Amount = 1.225m }, options), Is.EqualTo("{\"amount\":" + expected + "}"));
	}

	[Test]
	public void FactoryOptions_AreIndependentAndRespectNullHandling()
	{
		JsonSerializerOptions first = JsonSerializerOptionsFactory.Create(defaultIgnoreCondition: JsonIgnoreCondition.WhenWritingNull,
			preferredObjectCreationHandling: JsonObjectCreationHandling.Replace);
		JsonSerializerOptions second = JsonSerializerOptionsFactory.Create();
		first.Converters.Clear();
		Assert.That(second.Converters, Has.Count.EqualTo(2));
		Assert.That(first.PreferredObjectCreationHandling, Is.EqualTo(JsonObjectCreationHandling.Replace));
		Assert.That(_service.Serialize(new { Empty = (string?)null }, first), Is.EqualTo("{}"));
	}

	[TestCase(-1)]
	[TestCase(29)]
	public void InvalidPrecision_IsRejected(int precision)
	{
		Assert.Throws<ArgumentOutOfRangeException>(() => JsonSerializerOptionsFactory.Create(decimalPlaces: precision));
	}
}
