using System.Globalization;
using System.Text;
using Business.Models.Enums;
using Reporting.Contracts.Exceptions;
using Reporting.Contracts.Services.Calculation;
using Reporting.Contracts.Services.Definition;

namespace Reporting.Impl.Operations.ReportCsv;

/// <summary>
/// Writes report metadata and sequential tables into an in-memory CSV stream.
/// Uses captured result values without database access or recalculation.
/// Aligns monetary cells by currency identity rather than collection position.
/// Turnover supports Start/End or daily Date columns and blank supporting base cells.
/// Balance uses Date and may append the non-base reference rate table.
/// Quotes commas, quotes and line breaks while preserving stored business labels.
/// Empty results retain metadata and headers without synthetic data rows.
/// Cancellation or failure disposes the partial stream before returning an error.
/// </summary>
internal sealed class ReportCsvOperation : IReportCsvOperation
{
	public async Task<Stream> SaveCsv(ReportCalculationInfo calculation, CancellationToken cancellationToken = default)
	{
		cancellationToken.ThrowIfCancellationRequested();
		ArgumentNullException.ThrowIfNull(calculation);
		ReportMetadataInfo? metadata = calculation.MetadataInfo;
		ReportSettingsInfo? settings = calculation.SettingsInfo;
		if (settings is null || metadata is null || metadata.Type == ReportType.Undefined || !Enum.IsDefined(metadata.Type) ||
			metadata.Grouping == ReportGrouping.Undefined || !Enum.IsDefined(metadata.Grouping) ||
			metadata.Period == ReportPeriod.Undefined || !Enum.IsDefined(metadata.Period) || metadata.To is null ||
			settings.AmountPrecision is < 0 or > 4 || settings.RatePrecision is < 0 or > 4)
		{
			throw new InvalidReportDefinitionException("The report result has invalid metadata or numeric precision.");
		}
		bool turnover = metadata.Type == ReportType.Turnover;
		bool range = turnover && metadata.Period != ReportPeriod.Day;
		List<string> headers = range ? ["Start", "End"] : ["Date"];
		headers.AddRange(calculation.Currencies.Select(currency => currency.Code));
		headers.Add("All (Base)");
		string amountFormat = "F" + settings.AmountPrecision.ToString(CultureInfo.InvariantCulture);
		string rateFormat = "F" + settings.RatePrecision.ToString(CultureInfo.InvariantCulture);
		MemoryStream stream = new();
		try
		{
			using (StreamWriter writer = new(
				stream,
				new UTF8Encoding(true),
				1024,
				true))
			{
				writer.NewLine = "\r\n";
				async Task WriteRow(IEnumerable<string> cells)
				{
					cancellationToken.ThrowIfCancellationRequested();
					string line = string.Join(",", cells.Select(Escape));
					await writer.WriteLineAsync(line.AsMemory(), cancellationToken);
				}

				await WriteRow(["Name", calculation.Name]);
				await WriteRow(["Range", $"from {(metadata.From.HasValue ? Date(metadata.From) : "-")} to {Date(metadata.To)}"]);
				await WriteRow(["Type", metadata.Type.ToString()]);
				await WriteRow(["Period", metadata.Period.ToString()]);
				await WriteRow(["Grouping", metadata.Grouping.ToString()]);
				if (turnover)
				{
					await WriteRow(["Empty rows", metadata.HideEmptyPeriods == true ? "hidden" : "visible"]);
				}
				await WriteRow([]);
				if (calculation.Tables.Count == 0)
				{
					await WriteRow(headers);
				}
				foreach (ReportTableInfo table in calculation.Tables)
				{
					await WriteRow([table.Label]);
					await WriteRow(headers);
					foreach (ReportRowInfo row in table.Rows)
					{
						string label = row.Type switch
						{
							ReportRowType.OpeningBalance => "Open.Bal.",
							ReportRowType.TotalTurnover => "Total",
							ReportRowType.ClosingBalance => "Clos.Bal.",
							ReportRowType.Period => Date(range ? row.Start : row.End),
							_ => throw new InvalidReportDefinitionException("The report result contains an unknown row type.")
						};
						List<string> cells = [label];
						if (range)
						{
							cells[0] = row.Type == ReportRowType.Period ? label : string.Empty;
							cells.Add(row.Type == ReportRowType.Period ? Date(row.End) : label);
						}
						Dictionary<Guid, decimal> amounts = row.Amounts.ToDictionary(amount => amount.CurrencyId, amount => amount.Amount);
						foreach (ReportCurrencyInfo currency in calculation.Currencies)
						{
							if (!amounts.TryGetValue(currency.CurrencyId, out decimal amount))
							{
								throw new InvalidReportDefinitionException("The report row is missing a currency amount.");
							}
							cells.Add(amount.ToString(amountFormat, CultureInfo.InvariantCulture));
						}
						bool supporting = turnover && row.Type is ReportRowType.OpeningBalance or ReportRowType.ClosingBalance;
						cells.Add(supporting ? string.Empty : row.BaseAmount?.ToString(amountFormat, CultureInfo.InvariantCulture) ?? string.Empty);
						await WriteRow(cells);
					}
					await WriteRow([]);
				}
				List<ReportCurrencyInfo> foreign = calculation.Currencies.Where(currency => !currency.IsBase).ToList();
				if (!turnover && calculation.Tables.Count != 0 && foreign.Count != 0 && calculation.Rates.Count != 0)
				{
					await WriteRow(["Rates"]);
					await WriteRow(foreign.Select(currency => currency.Code).Prepend("Date"));
					foreach (ReportRateRowInfo row in calculation.Rates)
					{
						Dictionary<Guid, decimal> rates = row.Rates.ToDictionary(rate => rate.CurrencyId, rate => rate.Rate);
						List<string> cells = [Date(row.Date)];
						foreach (ReportCurrencyInfo currency in foreign)
						{
							if (!rates.TryGetValue(currency.CurrencyId, out decimal rate))
							{
								throw new InvalidReportDefinitionException("The report rate row is missing a currency rate.");
							}
							cells.Add(rate.ToString(rateFormat, CultureInfo.InvariantCulture));
						}
						await WriteRow(cells);
					}
				}
				await writer.FlushAsync(cancellationToken);
			}
			stream.Position = 0;
			return stream;
		}
		catch
		{
			await stream.DisposeAsync();
			throw;
		}
	}

	private static string Date(DateOnly? date) => date?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? string.Empty;

	private static string Escape(string value) => value.IndexOfAny([',', '"', '\r', '\n']) >= 0
		? "\"" + value.Replace("\"", "\"\"") + "\""
		: value;
}
