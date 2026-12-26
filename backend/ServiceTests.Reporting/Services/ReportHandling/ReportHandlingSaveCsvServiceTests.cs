using System.Globalization;
using System.Text;
using Business.Models.Enums;
using DataAccess.Contracts;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using NUnit.Framework;
using Reporting.Contracts.Services;
using Reporting.Contracts.Services.Calculation;
using Reporting.Contracts.Services.Definition;
using Reporting.Impl;
using Shared.Impl;

namespace ServiceTests.Reporting.Services.ReportHandling;

/// <summary>
/// Exercises CSV export through the public handling service.
/// Uses production composition without a database.
/// Verifies byte encoding, invariant values and escaped labels.
/// Covers daily, ranged Turnover and Balance layouts.
/// Checks currency identity alignment and reference rate order.
/// Ensures empty exports contain headers without synthetic rows.
/// Verifies cancellation and caller ownership of returned streams.
/// Export must neither query nor mutate persistence.
/// </summary>
[TestFixture(Category = "Local")]
public sealed class ReportHandlingSaveCsvServiceTests
{
	private ServiceProvider _provider = null!;
	private AsyncServiceScope _scope;
	private ILocalUnitOfWork _unit = null!;
	private IReportHandlingService _service = null!;
	private ReportCalculationInfo _result = null!;
	private readonly Guid _uah = Guid.NewGuid();
	private readonly Guid _usd = Guid.NewGuid();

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
		_result = new ReportCalculationInfo
		{
			Name = "Monthly report",
			MetadataInfo = new ReportMetadataInfo
			{
				Type = ReportType.Turnover, Grouping = ReportGrouping.Category, Period = ReportPeriod.Month,
				From = DateOnly.ParseExact("2026-07-15", "yyyy-MM-dd"),
				To = DateOnly.ParseExact("2026-07-31", "yyyy-MM-dd"), HideEmptyPeriods = true
			},
			SettingsInfo = new ReportSettingsInfo { AmountPrecision = 2, RatePrecision = 4 }
		};
		_result.Currencies.Add(new ReportCurrencyInfo { CurrencyId = _uah, Code = "UAH", IsBase = true });
		_result.Currencies.Add(new ReportCurrencyInfo { CurrencyId = _usd, Code = "USD" });
	}

	[TearDown]
	public async Task TearDown()
	{
		Assert.That(_unit.ReceivedCalls(), Is.Empty);
		await _scope.DisposeAsync();
		await _provider.DisposeAsync();
	}

	private ReportRowInfo Row(ReportRowType type, decimal? baseAmount)
	{
		ReportRowInfo row = new() { Type = type, BaseAmount = baseAmount };
		row.Amounts.Add(new ReportAmountInfo { CurrencyId = _usd, Amount = -2.5m });
		row.Amounts.Add(new ReportAmountInfo { CurrencyId = _uah, Amount = 0m });
		return row;
	}

	private async Task<string> Export()
	{
		await using Stream stream = await _service.SaveCsv(_result);
		Assert.That(stream.Position, Is.Zero);
		Assert.That(stream.CanRead, Is.True);
		byte[] bytes = new byte[3];
		await stream.ReadExactlyAsync(bytes);
		Assert.That(bytes, Is.EqualTo(new byte[] { 0xEF, 0xBB, 0xBF }));
		stream.Position = 0;
		using StreamReader reader = new(stream, Encoding.UTF8);
		return await reader.ReadToEndAsync();
	}

	[Test]
	public async Task Turnover_PreservesLayoutAmountsAndSupportingBlankBaseCells()
	{
		ReportTableInfo table = new() { Type = ReportTableType.Classification, Label = "Food" };
		table.Rows.Add(Row(ReportRowType.OpeningBalance, null));
		ReportRowInfo period = Row(ReportRowType.Period, -100.25m);
		period.Start = _result.MetadataInfo.From;
		period.End = _result.MetadataInfo.To;
		table.Rows.Add(period);
		table.Rows.Add(Row(ReportRowType.TotalTurnover, -100.25m));
		table.Rows.Add(Row(ReportRowType.ClosingBalance, null));
		_result.Tables.Add(table);
		_result.Tables.Add(new ReportTableInfo { Type = ReportTableType.Combined, Label = "All categories" });
		_result.Warnings.Add("Do not export this warning");
		CultureInfo previous = CultureInfo.CurrentCulture;
		try
		{
			CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("uk-UA");
			string csv = await Export();
			Assert.That(csv, Does.StartWith("Name,Monthly report\r\nRange,from 2026-07-15 to 2026-07-31\r\nType,Turnover\r\nPeriod,Month\r\nGrouping,Category\r\nEmpty rows,hidden\r\n\r\n"));
			Assert.That(csv, Does.Contain("Food\r\nStart,End,UAH,USD,All (Base)\r\n,Open.Bal.,0.00,-2.50,\r\n"));
			Assert.That(csv, Does.Contain("2026-07-15,2026-07-31,0.00,-2.50,-100.25\r\n"));
			Assert.That(csv, Does.Contain(",Total,0.00,-2.50,-100.25\r\n,Clos.Bal.,0.00,-2.50,\r\n\r\nAll categories"));
			Assert.That(csv, Does.Not.Contain("warning"));
		}
		finally
		{
			CultureInfo.CurrentCulture = previous;
		}
	}

	[Test]
	public async Task Daily_UsesSingleDateAndEscapesBusinessLabel()
	{
		_result.MetadataInfo.Period = ReportPeriod.Day;
		ReportTableInfo table = new() { Type = ReportTableType.Classification, Label = "Їжа, \"кава\"\r\nДім" };
		ReportRowInfo row = Row(ReportRowType.Period, 1m);
		row.Start = row.End = _result.MetadataInfo.From;
		table.Rows.Add(row);
		_result.Tables.Add(table);
		string csv = await Export();
		Assert.That(csv, Does.Contain("\"Їжа, \"\"кава\"\"\r\nДім\"\r\nDate,UAH,USD,All (Base)"));
		Assert.That(csv, Does.Contain("2026-07-15,0.00,-2.50,1.00"));
		Assert.That(csv, Does.Not.Contain("Start,End"));
	}

	[Test]
	public async Task Balance_AppendsNonBaseRatesAndUsesCapturedPrecision()
	{
		_result.MetadataInfo.Type = ReportType.Balance;
		_result.SettingsInfo.AmountPrecision = 3;
		_result.SettingsInfo.RatePrecision = 2;
		ReportTableInfo table = new() { Type = ReportTableType.Combined, Label = "All categories" };
		table.Rows.Add(Row(ReportRowType.OpeningBalance, -100m));
		ReportRowInfo row = Row(ReportRowType.Period, -101m);
		row.End = _result.MetadataInfo.To;
		table.Rows.Add(row);
		_result.Tables.Add(table);
		ReportRateRowInfo rate = new() { Date = _result.MetadataInfo.To!.Value };
		rate.Rates.Add(new ReportRateInfo { CurrencyId = _usd, Rate = 40.25m });
		_result.Rates.Add(rate);
		string csv = await Export();
		Assert.That(csv, Does.Not.Contain("Empty rows"));
		Assert.That(csv, Does.Contain("Open.Bal.,0.000,-2.500,-100.000"));
		Assert.That(csv, Does.Contain("\r\n\r\nRates\r\nDate,USD\r\n2026-07-31,40.25\r\n"));
	}

	[Test]
	public async Task EmptyResult_ExportsOnlyMetadataAndHeaders()
	{
		_result.MetadataInfo.From = null;
		string csv = await Export();
		Assert.That(csv, Does.Contain("Range,from - to 2026-07-31\r\n"));
		Assert.That(csv, Does.EndWith("\r\n\r\nStart,End,UAH,USD,All (Base)\r\n"));
		Assert.That(csv, Does.Not.Contain("No matching data"));
		Assert.That(csv, Does.Not.Contain("Rates"));
	}

	[Test]
	public async Task Export_CanBeRepeatedWithoutChangingTheResult()
	{
		string first = await Export();
		Assert.That(await Export(), Is.EqualTo(first));
		Assert.That(_result.Tables, Is.Empty);
		Assert.That(_result.Currencies, Has.Count.EqualTo(2));
	}

	[Test]
	public void Cancellation_DoesNotReturnPartialContent()
	{
		using CancellationTokenSource cancellation = new();
		cancellation.Cancel();
		Assert.ThrowsAsync<OperationCanceledException>(async () => await _service.SaveCsv(_result, cancellation.Token));
	}
}
