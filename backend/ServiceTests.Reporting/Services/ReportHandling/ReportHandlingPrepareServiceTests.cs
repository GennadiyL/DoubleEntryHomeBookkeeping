using System.Text.Json;
using Business.Models.Entities.Reporting;
using Business.Models.Enums;
using Business.Models.Exceptions;
using DataAccess.Contracts;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using NUnit.Framework;
using Reporting.Contracts.Exceptions;
using Reporting.Contracts.Services;
using Reporting.Contracts.Services.Definition;
using Reporting.Contracts.Services.Preparation;
using Reporting.Contracts.Services.Reports;
using Reporting.Impl;
using Shared.Contracts;
using Shared.Impl;

namespace ServiceTests.Reporting.Services.ReportHandling;

/// <summary>
/// Exercises run preparation through production service composition.
/// Substitutes catalog reads, transaction date lookup and the current date.
/// Verifies effective ranges and fractional period estimates.
/// Covers no data, empty selections and future automatic starts.
/// Checks current hierarchy inheritance and unassigned membership.
/// Confirms requested dates override saved date defaults.
/// Preparation never saves reports or normalizes stored Json.
/// Calculation is not invoked or reserved by preparation.
/// </summary>
[TestFixture(Category = "Local")]
public sealed class ReportHandlingPrepareServiceTests
{
	private ServiceProvider _provider = null!;
	private AsyncServiceScope _scope;
	private ILocalUnitOfWork _unit = null!;
	private IReportHandlingService _service = null!;
	private Report _report = null!;
	private ReportDefinitionInfo _definition = null!;
	private ReportRunInput _input = null!;
	private readonly Guid _root = Guid.NewGuid();
	private readonly Guid _child = Guid.NewGuid();
	private readonly Guid _element = Guid.NewGuid();
	private readonly Guid _account = Guid.NewGuid();
	private readonly DateTime _first = DateTime.SpecifyKind(DateTime.Parse("2020-01-01", System.Globalization.CultureInfo.InvariantCulture), DateTimeKind.Utc);

	[SetUp]
	public void SetUp()
	{
		_unit = Substitute.For<ILocalUnitOfWork>();
		IDateTimeService clock = Substitute.For<IDateTimeService>();
		clock.Today.Returns(DateTime.Parse("2026-12-05", System.Globalization.CultureInfo.InvariantCulture));
		ServiceCollection services = new();
		services.AddSharedModule();
		services.AddReportingModule();
		IUnitOfWorkFactory factory = Substitute.For<IUnitOfWorkFactory>();
		factory.CreateLocal().Returns(_unit);
		services.AddScoped<IUnitOfWorkFactory>(_ => factory);
		services.AddSingleton(clock);
		_provider = services.BuildServiceProvider(true);
		_scope = _provider.CreateAsyncScope();
		_service = _scope.ServiceProvider.GetRequiredService<IReportHandlingService>();
		_definition = new ReportDefinitionInfo
		{
			MetadataInfo = new ReportMetadataInfo { Type = ReportType.Turnover, Grouping = ReportGrouping.Category, Period = ReportPeriod.Day },
			Category = new ReportSelectionInfo(),
			Correspondent = new ReportSelectionInfo { All = true, IncludeUnassigned = true },
			Project = new ReportSelectionInfo { All = true, IncludeUnassigned = true }
		};
		_report = new Report { Id = Guid.NewGuid(), Name = "Report" };
		_definition.Category.IncludedGroupIds.Add(_root);
		_unit.ReportRepo.GetById(_report.Id, Arg.Any<CancellationToken>()).Returns(_report);
		_input = new ReportRunInput { ReportId = _report.Id, From = DateOnly.ParseExact("2026-01-01", "yyyy-MM-dd"), To = DateOnly.ParseExact("2026-03-03", "yyyy-MM-dd") };
		List<(Guid, Guid)> groups = [(_child, _root), (_root, _root)];
		List<(Guid, Guid)> elements = [(_element, _child)];
		_unit.CategoryGroupRepo.GetHierarchy(Arg.Any<CancellationToken>()).Returns(groups);
		_unit.CorrespondentGroupRepo.GetHierarchy(Arg.Any<CancellationToken>()).Returns(groups);
		_unit.ProjectGroupRepo.GetHierarchy(Arg.Any<CancellationToken>()).Returns(groups);
		_unit.CategoryRepo.GetGroupAssignments(Arg.Any<CancellationToken>()).Returns(elements);
		_unit.CorrespondentRepo.GetGroupAssignments(Arg.Any<CancellationToken>()).Returns(elements);
		_unit.ProjectRepo.GetGroupAssignments(Arg.Any<CancellationToken>()).Returns(elements);
		_unit.AccountRepo.GetIdsByClassifications(
			Arg.Any<ICollection<Guid?>>(),
			Arg.Any<ICollection<Guid?>>(),
			Arg.Any<ICollection<Guid?>>(),
			Arg.Any<CancellationToken>()).Returns(new List<Guid> { _account });
		_unit.TransactionEntryRepo.GetFirstConfirmedDate(Arg.Any<ICollection<Guid>>(), Arg.Any<CancellationToken>()).Returns(_first);
	}

	[TearDown]
	public async Task TearDown()
	{
		await _unit.DidNotReceiveWithAnyArgs().SaveChanges();
		_unit.ReportRepo.DidNotReceiveWithAnyArgs().Update(default!);
		await _scope.DisposeAsync();
		await _provider.DisposeAsync();
	}

	private void SaveDefinition() => _report.Json = JsonSerializer.Serialize(_definition);

	[TestCase(ReportPeriod.Day, 1)]
	[TestCase(ReportPeriod.Week, 7)]
	[TestCase(ReportPeriod.Month, 30)]
	[TestCase(ReportPeriod.Year, 365)]
	public async Task Estimate_UsesSimpleFractionalDayDifference(ReportPeriod period, int divisor)
	{
		_definition.MetadataInfo.Period = period;
		_definition.MetadataInfo.HideEmptyPeriods = true;
		SaveDefinition();
		ReportPreparationInfo result = await _service.Prepare(_input);
		Assert.That(result.EstimatedPeriods, Is.EqualTo(61m / divisor));
		Assert.That(result.RequiresConfirmation, Is.EqualTo(divisor == 1));
		Assert.That(result.NoMatchingData, Is.False);
	}

	[Test]
	public async Task Threshold_IsStrictlyGreaterThanSixty()
	{
		_input.To = _input.From!.Value.AddDays(60);
		SaveDefinition();
		ReportPreparationInfo result = await _service.Prepare(_input);
		Assert.That(result.RequiresConfirmation, Is.False);
		Assert.That(result.EstimatedPeriods, Is.EqualTo(60));
	}

	[Test]
	public async Task AutomaticDates_UseHistoryAndTodayWithoutSaving()
	{
		_input.From = _input.To = null;
		SaveDefinition();
		string original = _report.Json;
		ReportPreparationInfo result = await _service.Prepare(_input);
		Assert.That(result.EffectiveFrom, Is.EqualTo(DateOnly.FromDateTime(_first.ToLocalTime())));
		Assert.That(result.EffectiveTo, Is.EqualTo(DateOnly.ParseExact("2026-12-05", "yyyy-MM-dd")));
		Assert.That(_report.Json, Is.EqualTo(original));
	}

	[Test]
	public async Task NoHistory_LeavesAutomaticFromUnresolved()
	{
		_input.From = null;
		_unit.TransactionEntryRepo.GetFirstConfirmedDate(Arg.Any<ICollection<Guid>>(), Arg.Any<CancellationToken>()).Returns((DateTime?)null);
		SaveDefinition();
		ReportPreparationInfo result = await _service.Prepare(_input);
		Assert.That(result.NoMatchingData, Is.True);
		Assert.That(result.EffectiveFrom, Is.Null);
		Assert.That(result.EstimatedPeriods, Is.Zero);
		Assert.That(result.RequiresConfirmation, Is.False);
	}

	[Test]
	public async Task EmptySelection_SkipsTransactionLookup()
	{
		_definition.Category.All = false;
		_definition.Category.IncludedGroupIds.Clear();
		_definition.Category.IncludedGroupIds.Add(Guid.NewGuid());
		SaveDefinition();
		ReportPreparationInfo result = await _service.Prepare(_input);
		Assert.That(result.NoMatchingData, Is.True);
		Assert.That(result.Warnings, Is.Not.Empty);
		await _unit.TransactionEntryRepo.DidNotReceiveWithAnyArgs().GetFirstConfirmedDate(default!);
	}

	[Test]
	public async Task CurrentHierarchy_UsesOverridesAndIndependentUnassigned()
	{
		_definition.Category.ExcludedGroupIds.Add(_child);
		_definition.Category.IncludedElementIds.Add(_element);
		_definition.Correspondent.All = false;
		_definition.Correspondent.IncludedGroupIds.Add(_root);
		_definition.Correspondent.ExcludedElementIds.Add(_element);
		SaveDefinition();
		await _service.Prepare(_input);
		await _unit.AccountRepo.Received(1).GetIdsByClassifications(
			Arg.Is<ICollection<Guid?>>(ids => ids.Count == 1 && ids.Contains(_element)),
			Arg.Is<ICollection<Guid?>>(ids => ids.Count == 1 && ids.Contains(null)),
			Arg.Is<ICollection<Guid?>?>(ids => ids == null),
			Arg.Any<CancellationToken>());
	}

	[TestCase(true)]
	[TestCase(false)]
	public async Task CompleteSelection_OmitsFilterRegardlessOfAllFlag(bool all)
	{
		_definition.Category.All = all;
		_definition.Category.IncludeUnassigned = true;
		if (!all)
		{
			_definition.Category.IncludedElementIds.Add(_element);
		}
		SaveDefinition();
		await _service.Prepare(_input);
		await _unit.AccountRepo.Received(1).GetIdsByClassifications(
			Arg.Is<ICollection<Guid?>?>(ids => ids == null),
			Arg.Is<ICollection<Guid?>?>(ids => ids == null),
			Arg.Is<ICollection<Guid?>?>(ids => ids == null),
			Arg.Any<CancellationToken>());
	}

	[Test]
	public async Task FutureHistory_ReturnsNoDataWithoutConfirmation()
	{
		_input.From = null;
		_unit.TransactionEntryRepo.GetFirstConfirmedDate(Arg.Any<ICollection<Guid>>(), Arg.Any<CancellationToken>()).Returns(_first.AddYears(20));
		SaveDefinition();
		ReportPreparationInfo result = await _service.Prepare(_input);
		Assert.That(result.NoMatchingData, Is.True);
		Assert.That(result.EstimatedPeriods, Is.Zero);
		Assert.That(result.RequiresConfirmation, Is.False);
	}

	[Test]
	public void ReversedDates_AreRejected()
	{
		_input.From = _input.To!.Value.AddDays(1);
		Assert.ThrowsAsync<InvalidReportDefinitionException>(async () => await _service.Prepare(_input));
	}

	[Test]
	public void DeletedReport_IsRejected()
	{
		_report.DeleteRevision = 0;
		Assert.ThrowsAsync<ElementNotFoundException>(async () => await _service.Prepare(_input));
	}

	[Test]
	public void Cancellation_IsPreserved()
	{
		using CancellationTokenSource cancellation = new();
		cancellation.Cancel();
		Assert.ThrowsAsync<OperationCanceledException>(async () => await _service.Prepare(_input, cancellation.Token));
	}
}
