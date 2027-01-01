using System.Text.Json;
using System.Text.Json.Nodes;
using Business.Models.Enums;
using DataAccess.Contracts;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using NUnit.Framework;
using Reporting.Contracts.Exceptions;
using Reporting.Contracts.Services;
using Reporting.Contracts.Services.Definition;
using Reporting.Contracts.Validation;
using Reporting.Impl;
using Shared.Impl;

namespace ServiceTests.Reporting.Services.ReportHandling;

/// <summary>
/// Exercises saved definition deserialization through production composition.
/// Uses the real shared serializer and substituted persistence.
/// Verifies numeric enums and population of get-only selection collections.
/// Preserves missing IDs, duplicates and nullable date intent without cleanup.
/// Rejects malformed JSON and invalid definition settings.
/// Keeps serializer exceptions available as domain error causes.
/// Deserialization performs no catalog reads or persistent writes.
/// Each test has an isolated service scope and input definition.
/// </summary>
[TestFixture(Category = "Local")]
public sealed class ReportHandlingConvertToDefinitionServiceTests
{
	private ServiceProvider _provider = null!;
	private AsyncServiceScope _scope;
	private ILocalUnitOfWork _unit = null!;
	private IReportHandlingService _service = null!;
	private const string ValidJson = """
		{"MetadataInfo":{"Type":1,"Grouping":1,"Period":3},"Category":{},"Correspondent":{},"Project":{}}
		""";

	[SetUp]
	public void SetUp()
	{
		_unit = Substitute.For<ILocalUnitOfWork>();
		ServiceCollection services = new();
		services.AddSharedModule();
		services.AddReportingModule();
		IUnitOfWorkFactory factory = Substitute.For<IUnitOfWorkFactory>();
		factory.CreateLocal().Returns(_unit);
		services.AddScoped<IUnitOfWorkFactory>(_ => factory);
		_provider = services.BuildServiceProvider(true);
		_scope = _provider.CreateAsyncScope();
		_service = _scope.ServiceProvider.GetRequiredService<IReportHandlingService>();
		_unit.ClearReceivedCalls();
	}

	[TearDown]
	public async Task TearDown()
	{
		Assert.That(_unit.ReceivedCalls(), Is.Empty);
		await _scope.DisposeAsync();
		await _provider.DisposeAsync();
	}

	[Test]
	public async Task RoundTrip_PreservesAllSelectionListsAndSettings()
	{
		ReportDefinitionInfo input = new()
		{
			MetadataInfo = new ReportMetadataInfo
			{
				Type = ReportType.Balance, Grouping = ReportGrouping.Project, Period = ReportPeriod.Week,
				From = null,
				To = new DateOnly(
					2026,
					12,
					5),
				HideEmptyPeriods = true
			},
			Category = new ReportSelectionInfo { All = false, IncludeUnassigned = true },
			Correspondent = new ReportSelectionInfo(), Project = new ReportSelectionInfo()
		};
		foreach (ReportSelectionInfo selection in new[] { input.Category, input.Correspondent, input.Project })
		{
			Guid missing = Guid.NewGuid();
			selection.IncludedGroupIds.AddRange([missing, missing]);
			selection.ExcludedGroupIds.Add(Guid.NewGuid());
			selection.IncludedElementIds.Add(Guid.NewGuid());
			selection.ExcludedElementIds.Add(Guid.NewGuid());
		}
		string json = await _service.ConvertFromDefinition(input, false);
		ReportDefinitionInfo output = await _service.ConvertToDefinition(json);
		Assert.That(output.MetadataInfo, Is.EqualTo(input.MetadataInfo));
		Assert.That(output.Category.All, Is.False);
		Assert.That(output.Category.IncludeUnassigned, Is.True);
		Assert.That(await _service.ConvertFromDefinition(output, false), Is.EqualTo(json));
	}

	[Test]
	public async Task OptionalSettings_KeepDefaultsAndEmptyFilters()
	{
		ReportDefinitionInfo result = await _service.ConvertToDefinition(ValidJson);
		Assert.That(result.MetadataInfo.From, Is.Null);
		Assert.That(result.MetadataInfo.To, Is.Null);
		Assert.That(result.MetadataInfo.HideEmptyPeriods, Is.Null);
		Assert.That(result.Category.IncludedGroupIds, Is.Empty);
		Assert.That(result.Category.All, Is.False);
	}

	[TestCase(null)]
	[TestCase("")]
	[TestCase("  ")]
	[TestCase("null")]
	[TestCase("{")]
	[TestCase("[]")]
	[TestCase("{}")]
	public void InvalidJson_ThrowsDomainError(string? json)
	{
		Assert.ThrowsAsync<InvalidReportDefinitionException>(async () => await _service.ConvertToDefinition(json!));
	}

	[Test]
	public void MalformedJson_PreservesSerializerCause()
	{
		InvalidReportDefinitionException? exception = Assert.ThrowsAsync<InvalidReportDefinitionException>(async () => await _service.ConvertToDefinition("{"));
		Assert.That(exception!.InnerException, Is.InstanceOf<JsonException>());
	}

	[TestCase("MetadataInfo")]
	[TestCase("Category")]
	[TestCase("Correspondent")]
	[TestCase("Project")]
	public void MissingRequiredObject_IsRejected(string property)
	{
		JsonObject input = JsonNode.Parse(ValidJson)!.AsObject();
		input.Remove(property);
		Assert.ThrowsAsync<InvalidReportDefinitionException>(async () => await _service.ConvertToDefinition(input.ToJsonString()));
	}

	[TestCase("MetadataInfo")]
	[TestCase("Category")]
	public void NullRequiredObject_IsRejected(string property)
	{
		JsonObject input = JsonNode.Parse(ValidJson)!.AsObject();
		input[property] = null;
		Assert.ThrowsAsync<InvalidReportDefinitionException>(async () => await _service.ConvertToDefinition(input.ToJsonString()));
	}

	[TestCase("Type", 0)]
	[TestCase("Type", 99)]
	[TestCase("Grouping", 0)]
	[TestCase("Grouping", 99)]
	[TestCase("Period", 0)]
	[TestCase("Period", 99)]
	public void InvalidEnums_AreRejected(string property, int value)
	{
		JsonObject input = JsonNode.Parse(ValidJson)!.AsObject();
		input["MetadataInfo"]![property] = value;
		Assert.ThrowsAsync<InvalidReportDefinitionException>(async () => await _service.ConvertToDefinition(input.ToJsonString()));
	}

	[Test]
	public void StringEnums_AreNotSilentlyConverted()
	{
		JsonObject input = JsonNode.Parse(ValidJson)!.AsObject();
		input["MetadataInfo"]!["Type"] = "Turnover";
		Assert.ThrowsAsync<InvalidReportDefinitionException>(async () => await _service.ConvertToDefinition(input.ToJsonString()));
	}

	[Test]
	public void ReversedDates_AreRejected()
	{
		JsonObject input = JsonNode.Parse(ValidJson)!.AsObject();
		input["MetadataInfo"]!["From"] = "2026-12-05";
		input["MetadataInfo"]!["To"] = "2026-12-01";
		Assert.ThrowsAsync<InvalidReportDefinitionException>(async () => await _service.ConvertToDefinition(input.ToJsonString()));
	}

	[TestCase("IncludedGroupIds", "ExcludedGroupIds")]
	[TestCase("IncludedElementIds", "ExcludedElementIds")]
	public void ConflictingOverrides_AreRejected(string included, string excluded)
	{
		JsonObject input = JsonNode.Parse(ValidJson)!.AsObject();
		string id = Guid.NewGuid().ToString();
		input["Category"]![included] = new JsonArray(id);
		input["Category"]![excluded] = new JsonArray(id);
		Assert.ThrowsAsync<InvalidReportDefinitionException>(async () => await _service.ConvertToDefinition(input.ToJsonString()));
	}

	[Test]
	public void InvalidGuid_IsReportedAsDomainError()
	{
		JsonObject input = JsonNode.Parse(ValidJson)!.AsObject();
		input["Project"]!["IncludedElementIds"] = new JsonArray("not-a-guid");
		Assert.ThrowsAsync<InvalidReportDefinitionException>(async () => await _service.ConvertToDefinition(input.ToJsonString()));
	}

	[Test]
	public void Cancellation_IsPreserved()
	{
		using CancellationTokenSource cancellation = new();
		cancellation.Cancel();
		Assert.ThrowsAsync<OperationCanceledException>(async () => await _service.ConvertToDefinition(ValidJson, cancellation.Token));
	}

	[Test]
	public async Task Conversion_UsesSubstitutedValidator()
	{
		IReportDefinitionValidator validator = Substitute.For<IReportDefinitionValidator>();
		InvalidReportDefinitionException failure = new("Substituted validation failure.");
		validator.When(item => item.Validate(Arg.Any<ReportDefinitionInfo>())).Do(_ => throw failure);
		ServiceCollection services = new();
		services.AddSharedModule();
		services.AddReportingModule();
		IUnitOfWorkFactory factory = Substitute.For<IUnitOfWorkFactory>();
		factory.CreateLocal().Returns(_unit);
		services.AddScoped<IUnitOfWorkFactory>(_ => factory);
		services.AddScoped<IReportDefinitionValidator>(_ => validator);
		await using ServiceProvider provider = services.BuildServiceProvider(true);
		await using AsyncServiceScope scope = provider.CreateAsyncScope();
		IReportHandlingService service = scope.ServiceProvider.GetRequiredService<IReportHandlingService>();
		_unit.ClearReceivedCalls();
		InvalidReportDefinitionException? actual = Assert.ThrowsAsync<InvalidReportDefinitionException>(
			() => service.ConvertToDefinition(ValidJson));
		validator.Received(1).Validate(Arg.Any<ReportDefinitionInfo>());
		Assert.That(actual, Is.SameAs(failure));
		Assert.That(_unit.ReceivedCalls(), Is.Empty);
	}
}
