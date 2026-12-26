using System.Text.Json;
using Business.Models.Entities;
using Business.Models.Entities.Config;
using Business.Models.Entities.Reporting;
using Business.Models.Enums;
using DataAccess.Contracts;
using DataAccess.Contracts.Dtos.Reporting;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using NUnit.Framework;
using Reporting.Contracts.Exceptions;
using Reporting.Contracts.Services;
using Reporting.Contracts.Services.Calculation;
using Reporting.Contracts.Services.Definition;
using Reporting.Contracts.Services.Reports;
using Reporting.Impl;
using Shared.Contracts;
using Shared.Impl;

namespace ServiceTests.Reporting.Services.ReportHandling;

/// <summary>
/// Exercises independent calculation through production service composition.
/// Substitutes repository projections and the device date.
/// Covers historical turnover versus current-date balance valuation.
/// Verifies clipping, calendar periods and supporting balance rows.
/// Checks empty history, currency membership and classification inclusion.
/// Proves net-zero movement remains visible when hiding empty periods.
/// Tests per-entry and per-classification midpoint-to-even rounding.
/// No preparation call, database writes or user confirmation is required.
/// </summary>
[TestFixture(Category = "Local")]
public sealed class ReportHandlingCalculateServiceTests
{
	private static readonly string[] ExpectedCurrencyCodes = ["USD", "UAH"];
	private ServiceProvider _provider = null!;
	private AsyncServiceScope _scope;
	private ILocalUnitOfWork _unit = null!;
	private IReportHandlingService _service = null!;
	private ReportDefinitionInfo _definition = null!;
	private ReportRunInput _input = null!;
	private Report _report = null!;
	private List<ReportEntryInfo> _entries = null!;
	private List<ReportAccountBalanceInfo> _opening = null!;
	private List<ReportAccountInfo> _accounts = null!;
	private readonly Guid _root = Guid.NewGuid();
	private readonly Guid _category = Guid.NewGuid();
	private readonly Guid _secondCategory = Guid.NewGuid();
	private readonly Guid _account = Guid.NewGuid();
	private readonly Guid _secondAccount = Guid.NewGuid();
	private readonly Guid _baseCurrency = Guid.NewGuid();
	private readonly Guid _usd = Guid.NewGuid();

	[SetUp]
	public void SetUp()
	{
		_unit = Substitute.For<ILocalUnitOfWork>();
		IDateTimeService clock = Substitute.For<IDateTimeService>();
		clock.Today.Returns(DateTime.Parse("2026-10-31", System.Globalization.CultureInfo.InvariantCulture));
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
			MetadataInfo = new ReportMetadataInfo { Type = ReportType.Turnover, Grouping = ReportGrouping.Category, Period = ReportPeriod.Month },
			Category = new ReportSelectionInfo { All = true, IncludeUnassigned = true },
			Correspondent = new ReportSelectionInfo { All = true, IncludeUnassigned = true },
			Project = new ReportSelectionInfo { All = true, IncludeUnassigned = true }
		};
		_report = new Report { Id = Guid.NewGuid(), Name = "Report" };
		_input = new ReportRunInput { ReportId = _report.Id, From = Date("2026-09-01"), To = Date("2026-10-31") };
		_unit.ReportRepo.GetById(_report.Id, Arg.Any<CancellationToken>()).Returns(_report);
		_unit.SystemConfigRepo.GetAll(Arg.Any<CancellationToken>()).Returns(new List<SystemConfig>
		{
			new() { BaseCurrencyId = _baseCurrency, AmountPrecision = 2, RatePrecision = 4 }
		});
		_unit.CurrencyRepo.GetAll(Arg.Any<CancellationToken>()).Returns(new List<Currency>
		{
			new() { Id = _usd, Code = "USD", Name = "USD", EnglishName = "USD", Symbol = "$", Order = 0 },
			new() { Id = _baseCurrency, Code = "UAH", Name = "UAH", EnglishName = "UAH", Symbol = "UAH", Order = 1 }
		});
		List<(Guid, Guid)> groups = [(_root, _root)];
		List<(Guid, Guid)> elements = [(_category, _root), (_secondCategory, _root)];
		_unit.CategoryGroupRepo.GetHierarchy(Arg.Any<CancellationToken>()).Returns(groups);
		_unit.CorrespondentGroupRepo.GetHierarchy(Arg.Any<CancellationToken>()).Returns(groups);
		_unit.ProjectGroupRepo.GetHierarchy(Arg.Any<CancellationToken>()).Returns(groups);
		_unit.CategoryRepo.GetGroupAssignments(Arg.Any<CancellationToken>()).Returns(elements);
		_unit.CorrespondentRepo.GetGroupAssignments(Arg.Any<CancellationToken>()).Returns(elements);
		_unit.ProjectRepo.GetGroupAssignments(Arg.Any<CancellationToken>()).Returns(elements);
		_unit.CategoryGroupRepo.GetAll(Arg.Any<CancellationToken>()).Returns(new List<CategoryGroup> { new() { Id = _root, ParentId = _root, Name = "Root" } });
		_unit.CategoryRepo.GetAll(Arg.Any<CancellationToken>()).Returns(new List<Category>
		{
			new() { Id = _category, GroupId = _root, Name = "Same name", Order = 1 },
			new() { Id = _secondCategory, GroupId = _root, Name = "Same name", Order = 0 }
		});
		_accounts = new()
		{
			new() { AccountId = _account, CategoryId = _category, CurrencyId = _usd },
			new() { AccountId = _secondAccount, CategoryId = _secondCategory, CurrencyId = _usd }
		};
		_unit.AccountRepo.GetForReport(
			Arg.Any<ICollection<Guid?>?>(),
			Arg.Any<ICollection<Guid?>?>(),
			Arg.Any<ICollection<Guid?>?>(),
			Arg.Any<CancellationToken>()).Returns(_accounts);
		_unit.TransactionEntryRepo.GetFirstConfirmedDate(Arg.Any<ICollection<Guid>>(), Arg.Any<CancellationToken>()).Returns(Utc("2026-08-20"));
		_opening = new() { new() { AccountId = _account, Amount = 70 }, new() { AccountId = _secondAccount, Amount = 0 } };
		_entries = new()
		{
			new() { AccountId = _account, DateTime = Utc("2026-09-05"), Amount = 100, Rate = 41.3m, CumulativeAmount = 170 },
			new() { AccountId = _account, DateTime = Utc("2026-09-20"), Amount = 47, Rate = 43, CumulativeAmount = 217 }
		};
		_unit.TransactionEntryRepo.GetOpeningForReport(
			Arg.Any<ICollection<Guid>>(),
			Arg.Any<DateTime>(),
			Arg.Any<CancellationToken>()).Returns(_opening);
		_unit.TransactionEntryRepo.GetEntriesForReport(
			Arg.Any<ICollection<Guid>>(),
			Arg.Any<DateTime>(),
			Arg.Any<DateTime?>(),
			Arg.Any<CancellationToken>()).Returns(_entries);
		_unit.CurrencyRateRepo.GetForReport(
			Arg.Any<ICollection<Guid>>(),
			Arg.Any<DateOnly>(),
			Arg.Any<CancellationToken>()).Returns(new List<CurrencyRate>
			{
				new() { CurrencyId = _usd, Currency = null!, Date = Date("1970-01-01"), Rate = 40 },
				new() { CurrencyId = _usd, Currency = null!, Date = Date("2026-09-30"), Rate = 43 },
				new() { CurrencyId = _usd, Currency = null!, Date = Date("2026-10-31"), Rate = 45 }
			});
	}

	[TearDown]
	public async Task TearDown()
	{
		await _unit.DidNotReceiveWithAnyArgs().SaveChanges();
		_unit.ReportRepo.DidNotReceiveWithAnyArgs().Update(default!);
		await _scope.DisposeAsync();
		await _provider.DisposeAsync();
	}

	private DateOnly Date(string value) => DateOnly.ParseExact(value, "yyyy-MM-dd");
	private DateTime Utc(string value) => Date(value).ToDateTime(TimeOnly.MinValue, DateTimeKind.Local).ToUniversalTime();
	private async Task<ReportCalculationInfo> Calculate()
	{
		_report.Json = JsonSerializer.Serialize(_definition);
		ReportCalculationInfo result = await _service.Calculate(_input);
		Assert.That(result.Name, Is.EqualTo(_report.Name));
		return result;
	}

	[Test]
	public async Task Turnover_UsesHistoricalBaseAmountsAndSupportingCurrencyBalances()
	{
		ReportCalculationInfo result = await Calculate();
		Assert.That(result.Tables.Count, Is.EqualTo(2));
		List<ReportRowInfo> rows = result.Tables[0].Rows;
		ReportRowType[] expectedTypes = [ReportRowType.OpeningBalance, ReportRowType.Period, ReportRowType.Period, ReportRowType.TotalTurnover, ReportRowType.ClosingBalance];
		Assert.That(rows.Select(row => row.Type), Is.EqualTo(expectedTypes));
		Assert.That(rows.Select(row => row.Amounts[0].Amount), Is.EqualTo(new decimal[] { 70, 147, 0, 147, 217 }));
		Assert.That(rows.Select(row => row.BaseAmount), Is.EqualTo(new decimal?[] { null, 6151, 0, 6151, null }));
		Assert.That(result.Currencies.Select(currency => currency.Code), Is.EqualTo(ExpectedCurrencyCodes));
		Assert.That(rows.All(row => row.Amounts[1].Amount == 0), Is.True);
		Assert.That(result.Tables[^1].Label, Is.EqualTo("All Categories"));
		Assert.That(result.Rates, Is.Empty);
		await _unit.CurrencyRateRepo.DidNotReceiveWithAnyArgs().GetForReport(
			default!,
			default,
			default);
	}

	[Test]
	public async Task Balance_RevaluesEveryPeriodWithoutAddingHistoricalBaseTurnover()
	{
		_definition.MetadataInfo.Type = ReportType.Balance;
		_definition.MetadataInfo.HideEmptyPeriods = true;
		ReportCalculationInfo result = await Calculate();
		List<ReportRowInfo> rows = result.Tables[0].Rows;
		Assert.That(rows.Select(row => row.Amounts[0].Amount), Is.EqualTo(new decimal[] { 70, 217, 217 }));
		Assert.That(rows.Select(row => row.BaseAmount), Is.EqualTo(new decimal?[] { 2800, 9331, 9765 }));
		Assert.That(rows.All(row => row.Start == null), Is.True);
		Assert.That(result.Rates.Select(row => row.Date), Is.EqualTo(new[] { Date("2026-08-31"), Date("2026-09-30"), Date("2026-10-31") }));
		Assert.That(result.Rates.Select(row => row.Rates.Single().Rate), Is.EqualTo(new decimal[] { 40, 43, 45 }));
	}

	[Test]
	public async Task HiddenPeriods_RetainNetZeroMovementAndCombineMatchingPeriods()
	{
		_definition.MetadataInfo.HideEmptyPeriods = true;
		_entries.Add(new() { AccountId = _secondAccount, DateTime = Utc("2026-10-05"), Amount = 10, Rate = 1, CumulativeAmount = 10 });
		_entries.Add(new() { AccountId = _secondAccount, DateTime = Utc("2026-10-05"), Amount = -10, Rate = 1, CumulativeAmount = 0 });
		ReportCalculationInfo result = await Calculate();
		Assert.That(result.Tables.Count, Is.EqualTo(3));
		Assert.That(result.Tables[0].ClassificationId, Is.EqualTo(_secondCategory));
		Assert.That(result.Tables[0].Rows.Count, Is.EqualTo(4));
		Assert.That(result.Tables[0].Rows[1].Amounts[0].Amount, Is.Zero);
		Assert.That(result.Tables[0].Rows[1].End, Is.EqualTo(Date("2026-10-31")));
		Assert.That(result.Tables[^1].Rows.Count, Is.EqualTo(5));
	}

	[Test]
	public async Task OpeningOnly_RetainsClassificationButHidesAllMovementRows()
	{
		_entries.Clear();
		_definition.MetadataInfo.HideEmptyPeriods = true;
		ReportCalculationInfo result = await Calculate();
		Assert.That(result.Tables[0].Rows.Select(row => row.Type), Is.EqualTo(new[] { ReportRowType.OpeningBalance, ReportRowType.TotalTurnover, ReportRowType.ClosingBalance }));
		Assert.That(result.Tables[0].Rows[^1].Amounts[0].Amount, Is.EqualTo(70));
	}

	[Test]
	public async Task Balance_CombinedBaseSumsRoundedClassifications()
	{
		_entries.Clear();
		_opening[0].Amount = _opening[1].Amount = 0.01m;
		_definition.MetadataInfo.Type = ReportType.Balance;
		_unit.CurrencyRateRepo.GetForReport(
			Arg.Any<ICollection<Guid>>(),
			Arg.Any<DateOnly>(),
			Arg.Any<CancellationToken>()).Returns(new List<CurrencyRate>
			{
				new() { CurrencyId = _usd, Currency = null!, Date = Date("1970-01-01"), Rate = 0.5m }
			});
		ReportCalculationInfo result = await Calculate();
		Assert.That(result.Tables.Count, Is.EqualTo(3));
		Assert.That(result.Tables[^1].Rows[0].Amounts[0].Amount, Is.EqualTo(0.02m));
		Assert.That(result.Tables[^1].Rows[0].BaseAmount, Is.Zero);
	}

	[Test]
	public async Task Turnover_RoundsEachEntryBeforeSumming()
	{
		_entries[0].Amount = _entries[1].Amount = 0.01m;
		_entries[0].Rate = _entries[1].Rate = 0.5m;
		_entries[0].CumulativeAmount = 70.01m;
		_entries[1].CumulativeAmount = 70.02m;
		ReportCalculationInfo result = await Calculate();
		Assert.That(result.Tables[0].Rows[1].BaseAmount, Is.Zero);
		Assert.That(result.Tables[0].Rows[^1].Amounts[0].Amount, Is.EqualTo(70.02m));
	}

	[TestCase(ReportPeriod.Week, "2026-09-16", "2026-09-23", "2026-09-20", 2)]
	[TestCase(ReportPeriod.Month, "2026-09-16", "2026-10-15", "2026-09-30", 2)]
	[TestCase(ReportPeriod.Year, "2026-09-16", "2027-01-15", "2026-12-31", 2)]
	[TestCase(ReportPeriod.Day, "2026-09-16", "2026-09-18", "2026-09-16", 3)]
	[TestCase(ReportPeriod.Month, "2028-02-15", "2028-03-01", "2028-02-29", 2)]
	public async Task Periods_UseCalendarAndClippedBoundaries(
		ReportPeriod period,
		string from,
		string to,
		string firstEnd,
		int count)
	{
		_entries.Clear();
		_definition.MetadataInfo.Period = period;
		_input.From = Date(from);
		_input.To = Date(to);
		ReportCalculationInfo result = await Calculate();
		List<ReportRowInfo> rows = result.Tables[0].Rows.Where(row => row.Type == ReportRowType.Period).ToList();
		Assert.That(rows.Count, Is.EqualTo(count));
		Assert.That(rows[0].Start, Is.EqualTo(Date(from)));
		Assert.That(rows[0].End, Is.EqualTo(Date(firstEnd)));
		Assert.That(rows[^1].End, Is.EqualTo(Date(to)));
		await _unit.TransactionEntryRepo.Received(1).GetEntriesForReport(
			Arg.Any<ICollection<Guid>>(),
			Utc(from),
			Date(to).AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Local).ToUniversalTime(),
			Arg.Any<CancellationToken>());
	}

	[Test]
	public async Task AutomaticDates_ResolveIndependentlyAndDoNotModifySavedDefinition()
	{
		_input.From = _input.To = null;
		_opening[0].Amount = 0;
		ReportCalculationInfo result = await Calculate();
		Assert.That(result.MetadataInfo.From, Is.EqualTo(Date("2026-08-20")));
		Assert.That(result.MetadataInfo.To, Is.EqualTo(Date("2026-10-31")));
		Assert.That(_definition.MetadataInfo.From, Is.Null);
	}

	[Test]
	public async Task NoHistory_ReturnsMetadataAndCurrencyColumnsWithoutTablesOrRates()
	{
		_input.From = null;
		_unit.TransactionEntryRepo.GetFirstConfirmedDate(Arg.Any<ICollection<Guid>>(), Arg.Any<CancellationToken>()).Returns((DateTime?)null);
		ReportCalculationInfo result = await Calculate();
		Assert.That(result.MetadataInfo.From, Is.Null);
		Assert.That(result.Tables, Is.Empty);
		Assert.That(result.Rates, Is.Empty);
		Assert.That(result.Currencies.Count, Is.EqualTo(2));
		Assert.That(result.Warnings, Is.Not.Empty);
	}

	[Test]
	public async Task ZeroOpeningWithoutMovement_OmitsAllTables()
	{
		_entries.Clear();
		_opening[0].Amount = 0;
		ReportCalculationInfo result = await Calculate();
		Assert.That(result.Tables, Is.Empty);
		Assert.That(result.Rates, Is.Empty);
	}

	[Test]
	public async Task Unassigned_IsFirstAndBaseOnlyBalanceHasNoRates()
	{
		_entries.Clear();
		_accounts[0].CategoryId = null;
		_accounts[0].CurrencyId = _accounts[1].CurrencyId = _baseCurrency;
		_opening[1].Amount = 5;
		_definition.MetadataInfo.Type = ReportType.Balance;
		ReportCalculationInfo result = await Calculate();
		Assert.That(result.Currencies.Single().IsBase, Is.True);
		Assert.That(result.Tables[0].Label, Is.EqualTo("Unassigned"));
		Assert.That(result.Tables[^1].Rows[0].BaseAmount, Is.EqualTo(75));
		Assert.That(result.Rates, Is.Empty);
	}

	[Test]
	public void ReversedDates_AreRejected()
	{
		_input.From = _input.To!.Value.AddDays(1);
		Assert.ThrowsAsync<InvalidReportDefinitionException>(async () => await Calculate());
	}

	[Test]
	public void Cancellation_IsPreserved()
	{
		using CancellationTokenSource cancellation = new();
		cancellation.Cancel();
		Assert.ThrowsAsync<OperationCanceledException>(async () => await _service.Calculate(_input, cancellation.Token));
	}

	[Test]
	public async Task Balance_PartialPeriodsUseOpeningAndActualEndRates()
	{
		_definition.MetadataInfo.Type = ReportType.Balance;
		_input.From = Date("2026-09-15");
		_input.To = Date("2026-10-15");
		_entries.RemoveAt(0);
		_opening[0].Amount = 170;
		ReportCalculationInfo result = await Calculate();
		Assert.That(result.Rates.Select(row => row.Date), Is.EqualTo(new[] { Date("2026-09-14"), Date("2026-09-30"), Date("2026-10-15") }));
		Assert.That(result.Rates.Select(row => row.Rates.Single().Rate), Is.EqualTo(new decimal[] { 40, 43, 43 }));
		Assert.That(result.Tables[0].Rows.Select(row => row.BaseAmount), Is.EqualTo(new decimal?[] { 6800, 9331, 9331 }));
	}

	[TestCase(ReportGrouping.Correspondent, "All Correspondents")]
	[TestCase(ReportGrouping.Project, "All Projects")]
	public async Task Grouping_UsesCurrentAccountDimension(ReportGrouping grouping, string combinedLabel)
	{
		_definition.MetadataInfo.Grouping = grouping;
		_accounts[0].CorrespondentId = _accounts[0].ProjectId = _category;
		_accounts[1].CorrespondentId = _accounts[1].ProjectId = _category;
		_opening[1].Amount = 5;
		_unit.CorrespondentGroupRepo.GetAll(Arg.Any<CancellationToken>()).Returns(new List<CorrespondentGroup> { new() { Id = _root, ParentId = _root, Name = "Root" } });
		_unit.ProjectGroupRepo.GetAll(Arg.Any<CancellationToken>()).Returns(new List<ProjectGroup> { new() { Id = _root, ParentId = _root, Name = "Root" } });
		_unit.CorrespondentRepo.GetAll(Arg.Any<CancellationToken>()).Returns(new List<Correspondent> { new() { Id = _category, GroupId = _root, Name = "Current correspondent" } });
		_unit.ProjectRepo.GetAll(Arg.Any<CancellationToken>()).Returns(new List<Project> { new() { Id = _category, GroupId = _root, Name = "Current project" } });
		ReportCalculationInfo result = await Calculate();
		Assert.That(result.Tables.Count, Is.EqualTo(2));
		Assert.That(result.Tables[0].Rows[0].Amounts[0].Amount, Is.EqualTo(75));
		Assert.That(result.Tables[0].Label, Is.EqualTo(grouping == ReportGrouping.Project ? "Current project" : "Current correspondent"));
		Assert.That(result.Tables[^1].Label, Is.EqualTo(combinedLabel));
	}

	[Test]
	public async Task OppositeCurrencyBalances_AreRetainedWhenBaseValueCancels()
	{
		_entries.Clear();
		_accounts[1].CurrencyId = _baseCurrency;
		_accounts[1].CategoryId = _category;
		_opening[0].Amount = 1;
		_opening[1].Amount = -40;
		_definition.MetadataInfo.Type = ReportType.Balance;
		ReportCalculationInfo result = await Calculate();
		Assert.That(result.Tables.Count, Is.EqualTo(2));
		Assert.That(result.Tables[0].Rows[0].BaseAmount, Is.Zero);
		Assert.That(result.Tables[0].Rows[0].Amounts.Select(amount => amount.Amount), Is.EqualTo(new decimal[] { 1, -40 }));
	}

	[Test]
	public void Balance_MissingRatesFailWithoutPartialResult()
	{
		_definition.MetadataInfo.Type = ReportType.Balance;
		_unit.CurrencyRateRepo.GetForReport(
			Arg.Any<ICollection<Guid>>(),
			Arg.Any<DateOnly>(),
			Arg.Any<CancellationToken>()).Returns(new List<CurrencyRate>());
		Assert.ThrowsAsync<InvalidOperationException>(async () => await Calculate());
	}

	[Test]
	public void Turnover_OverflowIsNotSilentlyTruncated()
	{
		_entries[0].Amount = decimal.MaxValue;
		_entries[0].Rate = 2;
		Assert.ThrowsAsync<OverflowException>(async () => await Calculate());
	}
}
