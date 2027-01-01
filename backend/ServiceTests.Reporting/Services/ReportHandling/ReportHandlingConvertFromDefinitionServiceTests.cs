using System.Text.Json;
using System.Text.Json.Serialization;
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
/// Exercises definition conversion through production service composition.
/// Uses the real shared serializer and substituted catalog repositories.
/// Verifies numeric enum encoding and preserved nullable settings.
/// Checks inheritance, missing identities and redundant selection cleanup.
/// Covers explicit exclusions, empty groups and independent Unassigned selection.
/// Confirms that cleanup does not mutate the supplied definition.
/// Rejects invalid settings and conflicts before catalog reads.
/// Serialization without cleanup must not access the database or write state.
/// </summary>
[TestFixture(Category = "Local")]
public sealed class ReportHandlingConvertFromDefinitionServiceTests
{
	private static readonly JsonSerializerOptions ReadOptions = new() { PreferredObjectCreationHandling = JsonObjectCreationHandling.Populate };
	private ServiceProvider _provider = null!;
	private AsyncServiceScope _scope;
	private ILocalUnitOfWork _unit = null!;
	private IReportHandlingService _service = null!;
	private ReportDefinitionInfo _definition = null!;
	private readonly Guid _root = Guid.NewGuid();
	private readonly Guid _child = Guid.NewGuid();
	private readonly Guid _leaf = Guid.NewGuid();
	private readonly Guid _element = Guid.NewGuid();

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
		_definition = new ReportDefinitionInfo
		{
			MetadataInfo = new ReportMetadataInfo { Type = ReportType.Turnover, Grouping = ReportGrouping.Category, Period = ReportPeriod.Month },
			Category = new ReportSelectionInfo(), Correspondent = new ReportSelectionInfo(), Project = new ReportSelectionInfo()
		};
		List<(Guid Id, Guid ParentId)> groups = [(_leaf, _child), (_child, _root), (_root, _root)];
		List<(Guid Id, Guid GroupId)> elements = [(_element, _leaf)];
		_unit.CategoryGroupRepo.GetHierarchy(Arg.Any<CancellationToken>()).Returns(groups);
		_unit.CategoryRepo.GetGroupAssignments(Arg.Any<CancellationToken>()).Returns(elements);
		_unit.CorrespondentGroupRepo.GetHierarchy(Arg.Any<CancellationToken>()).Returns(groups);
		_unit.CorrespondentRepo.GetGroupAssignments(Arg.Any<CancellationToken>()).Returns(elements);
		_unit.ProjectGroupRepo.GetHierarchy(Arg.Any<CancellationToken>()).Returns(groups);
		_unit.ProjectRepo.GetGroupAssignments(Arg.Any<CancellationToken>()).Returns(elements);
	}

	[TearDown]
	public async Task TearDown()
	{
		await _scope.DisposeAsync();
		await _provider.DisposeAsync();
	}

	private static ReportDefinitionInfo Read(string json) => JsonSerializer.Deserialize<ReportDefinitionInfo>(json,
		ReadOptions)!;

	private async Task AssertNoReadsOrWrites()
	{
		await _unit.CategoryGroupRepo.DidNotReceiveWithAnyArgs().GetHierarchy();
		await _unit.CategoryRepo.DidNotReceiveWithAnyArgs().GetGroupAssignments();
		await _unit.CorrespondentGroupRepo.DidNotReceiveWithAnyArgs().GetHierarchy();
		await _unit.CorrespondentRepo.DidNotReceiveWithAnyArgs().GetGroupAssignments();
		await _unit.ProjectGroupRepo.DidNotReceiveWithAnyArgs().GetHierarchy();
		await _unit.ProjectRepo.DidNotReceiveWithAnyArgs().GetGroupAssignments();
		await _unit.DidNotReceiveWithAnyArgs().SaveChanges();
	}

	[Test]
	public async Task WithoutCleanup_PreservesMissingIdsDuplicatesAndNumericEnums()
	{
		Guid missing = Guid.NewGuid();
		_definition.Category.IncludedGroupIds.AddRange([missing, missing]);
		_definition.MetadataInfo.HideEmptyPeriods = null;
		string json = await _service.ConvertFromDefinition(_definition, false);
		using JsonDocument document = JsonDocument.Parse(json);
		JsonElement metadata = document.RootElement.GetProperty("MetadataInfo");
		Assert.That(metadata.GetProperty("Type").GetInt32(), Is.EqualTo(1));
		Assert.That(metadata.GetProperty("Grouping").GetInt32(), Is.EqualTo(1));
		Assert.That(metadata.GetProperty("Period").GetInt32(), Is.EqualTo(3));
		Assert.That(metadata.GetProperty("From").ValueKind, Is.EqualTo(JsonValueKind.Null));
		Assert.That(metadata.GetProperty("To").ValueKind, Is.EqualTo(JsonValueKind.Null));
		Assert.That(metadata.TryGetProperty("Id", out _), Is.False);
		Assert.That(Read(json).Category.IncludedGroupIds, Is.EqualTo(new[] { missing, missing }));
		await AssertNoReadsOrWrites();
	}

	[Test]
	public async Task Cleanup_RemovesRedundantAndMissingIdsWithoutMutatingInput()
	{
		Guid missing = Guid.NewGuid();
		_definition.Category.IncludedGroupIds.AddRange([_child, _child, _leaf, missing]);
		_definition.Category.IncludedElementIds.Add(_element);
		_definition.Category.IncludeUnassigned = true;
		ReportDefinitionInfo result = Read(await _service.ConvertFromDefinition(_definition, true));
		Assert.That(result.Category.IncludedGroupIds, Is.EqualTo(new[] { _child }));
		Assert.That(result.Category.IncludedElementIds, Is.Empty);
		Assert.That(result.Category.IncludeUnassigned, Is.True);
		Assert.That(_definition.Category.IncludedGroupIds, Is.EqualTo(new[] { _child, _child, _leaf, missing }));
		Assert.That(_definition.Category.IncludedElementIds, Does.Contain(_element));
		await _unit.DidNotReceiveWithAnyArgs().SaveChanges();
	}

	[Test]
	public async Task Cleanup_RootAllowsExclusionsAndReinclusion()
	{
		_definition.Category.IncludedGroupIds.AddRange([_root, _leaf]);
		_definition.Category.ExcludedGroupIds.Add(_child);
		_definition.Category.ExcludedElementIds.Add(_element);
		ReportSelectionInfo result = Read(await _service.ConvertFromDefinition(_definition, true)).Category;
		Assert.That(result.All, Is.False);
		Assert.That(result.IncludeUnassigned, Is.False);
		Assert.That(result.IncludedGroupIds, Is.EqualTo(new[] { _root, _leaf }));
		Assert.That(result.ExcludedGroupIds, Is.EqualTo(new[] { _child }));
		Assert.That(result.ExcludedElementIds, Is.EqualTo(new[] { _element }));
	}

	[Test]
	public async Task Cleanup_PreservesSelectedEmptyGroupsAndNormalizesEveryFilter()
	{
		_unit.CategoryRepo.GetGroupAssignments(Arg.Any<CancellationToken>()).Returns(new List<(Guid, Guid)>());
		_definition.Category.IncludedGroupIds.Add(_leaf);
		_definition.Correspondent.ExcludedGroupIds.Add(_child);
		_definition.Project.All = true;
		_definition.Project.IncludeUnassigned = true;
		_definition.Project.IncludedGroupIds.Add(_root);
		ReportDefinitionInfo result = Read(await _service.ConvertFromDefinition(_definition, true));
		Assert.That(result.Category.IncludedGroupIds, Does.Contain(_leaf));
		Assert.That(result.Correspondent.ExcludedGroupIds, Is.Empty);
		Assert.That(result.Project.IncludedGroupIds, Is.Empty);
		Assert.That(result.Project.All, Is.True);
	}

	[TestCase(false)]
	[TestCase(true)]
	public async Task AllWithoutUnassigned_IsRejectedBeforeCleanup(bool cleanup)
	{
		_definition.Category.All = true;
		Assert.ThrowsAsync<InvalidReportDefinitionException>(async () => await _service.ConvertFromDefinition(_definition, cleanup));
		await AssertNoReadsOrWrites();
	}

	[TestCase(false, false)]
	[TestCase(false, true)]
	[TestCase(true, false)]
	[TestCase(true, true)]
	public async Task AllWithExclusions_IsRejectedBeforeCleanup(bool cleanup, bool group)
	{
		_definition.Category.All = true;
		_definition.Category.IncludeUnassigned = true;
		(group ? _definition.Category.ExcludedGroupIds : _definition.Category.ExcludedElementIds).Add(Guid.NewGuid());
		Assert.ThrowsAsync<InvalidReportDefinitionException>(async () => await _service.ConvertFromDefinition(_definition, cleanup));
		await AssertNoReadsOrWrites();
	}

	[TestCase(false)]
	[TestCase(true)]
	public async Task ConflictingOverrides_AreRejectedEvenWhenMissing(bool cleanup)
	{
		Guid missing = Guid.NewGuid();
		_definition.Project.IncludedElementIds.Add(missing);
		_definition.Project.ExcludedElementIds.Add(missing);
		Assert.ThrowsAsync<InvalidReportDefinitionException>(async () => await _service.ConvertFromDefinition(_definition, cleanup));
		await AssertNoReadsOrWrites();
	}

	[TestCase(0)]
	[TestCase(99)]
	public async Task InvalidEnum_IsRejectedBeforeCleanup(int value)
	{
		_definition.MetadataInfo.Period = (ReportPeriod)value;
		Assert.ThrowsAsync<InvalidReportDefinitionException>(async () => await _service.ConvertFromDefinition(_definition, true));
		await AssertNoReadsOrWrites();
	}

	[Test]
	public async Task InvalidRange_IsRejectedBeforeCleanup()
	{
		_definition.MetadataInfo.From = new DateOnly(2026, 11, 30);
		_definition.MetadataInfo.To = new DateOnly(2026, 11, 1);
		Assert.ThrowsAsync<InvalidReportDefinitionException>(async () => await _service.ConvertFromDefinition(_definition, true));
		await AssertNoReadsOrWrites();
	}

	[Test]
	public async Task MissingFilter_IsRejectedBeforeCleanup()
	{
		_definition.Correspondent = null!;
		Assert.ThrowsAsync<InvalidReportDefinitionException>(async () => await _service.ConvertFromDefinition(_definition, true));
		await AssertNoReadsOrWrites();
	}

	[Test]
	public async Task CanceledCall_DoesNotReadOrSerialize()
	{
		using CancellationTokenSource cancellation = new();
		cancellation.Cancel();
		Assert.ThrowsAsync<OperationCanceledException>(async () => await _service.ConvertFromDefinition(_definition, true, cancellation.Token));
		await AssertNoReadsOrWrites();
	}

	[Test]
	public void InvalidHierarchy_FailsWithoutModifyingSelections()
	{
		_unit.CategoryGroupRepo.GetHierarchy(Arg.Any<CancellationToken>()).Returns(new List<(Guid, Guid)> { (_child, _leaf), (_leaf, _child) });
		_definition.Category.IncludedGroupIds.Add(_child);
		Assert.ThrowsAsync<InvalidReportDefinitionException>(async () => await _service.ConvertFromDefinition(_definition, true));
		Assert.That(_definition.Category.IncludedGroupIds, Is.EqualTo(new[] { _child }));
	}

	[Test]
	public async Task Cleanup_IsIdempotentAndSupportsRepeatedSerialization()
	{
		_definition.Category.IncludedGroupIds.AddRange([_root, _child]);
		_definition.Category.ExcludedElementIds.Add(_element);
		string first = await _service.ConvertFromDefinition(_definition, true);
		string second = await _service.ConvertFromDefinition(Read(first), true);
		Assert.That(second, Is.EqualTo(first));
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
			() => service.ConvertFromDefinition(_definition, true));
		validator.Received(1).Validate(_definition);
		Assert.That(actual, Is.SameAs(failure));
		Assert.That(_unit.ReceivedCalls(), Is.Empty);
	}
}
