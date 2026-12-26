using Business.Models.Entities;
using Business.Models.Entities.Config;
using Business.Models.Entities.Reporting;
using Business.Models.Enums;
using Business.Models.Exceptions;
using DataAccess.Contracts;
using DataAccess.Contracts.Dtos.Reporting;
using Reporting.Contracts.Exceptions;
using Reporting.Contracts.Services.Calculation;
using Reporting.Contracts.Services.Definition;
using Reporting.Contracts.Services.Reports;
using Reporting.Impl.Operations.ConvertToDefinition;
using Reporting.Impl.Operations.ReportSelection;
using Shared.Contracts;

namespace Reporting.Impl.Operations.ReportCalculate;

/// <summary>
/// Calculates independent Balance and Turnover reports from current data.
/// Resolves current classification membership without selection cleanup.
/// Reads one opening balance per account and only entries inside the range.
/// Advances cumulative balances in database accounting order.
/// Values Balance currency totals using dated rates and configured rounding.
/// Turnover instead sums individually rounded historical entry base amounts.
/// Builds classification tables, combined totals and optional reference rates.
/// Uses ordinary reads without saving dates or creating a transaction.
/// </summary>
internal sealed class ReportCalculateOperation : IReportCalculateOperation
{
	private readonly ISharedContext _sharedContext;
	private readonly IUnitOfWorkFactory _unitOfWorkFactory;
	private readonly IConvertToDefinitionOperation _convert;
	private readonly IReportSelectionOperation _selection;

	public ReportCalculateOperation(
		ISharedContext sharedContext,
		IUnitOfWorkFactory unitOfWorkFactory,
		IConvertToDefinitionOperation convert,
		IReportSelectionOperation selection)
	{
		_sharedContext = sharedContext;
		_unitOfWorkFactory = unitOfWorkFactory;
		_convert = convert;
		_selection = selection;
	}

	public async Task<ReportCalculationInfo> Calculate(ReportRunInput command, CancellationToken cancellationToken = default)
	{
		cancellationToken.ThrowIfCancellationRequested();
		if (command is null || command.ReportId == Guid.Empty)
		{
			throw new InvalidReportDefinitionException("A saved report identity is required.");
		}
		DateOnly to = command.To ?? DateOnly.FromDateTime(_sharedContext.DateTimeService.Today);
		if (command.From > to)
		{
			throw new InvalidReportDefinitionException("The report start date must not follow its end date.");
		}
		Report? report = await _unitOfWorkFactory.CreateLocal().ReportRepo.GetById(command.ReportId, cancellationToken);
		if (report is null || report.DeleteRevision.HasValue)
		{
			throw new ElementNotFoundException("The report does not exist or is deleted.");
		}
		ReportDefinitionInfo definition = await _convert.ConvertToDefinition(report.Json, cancellationToken);
		ICollection<SystemConfig> configs = await _unitOfWorkFactory.CreateLocal().SystemConfigRepo.GetAll(cancellationToken);
		if (configs.Count != 1)
		{
			throw new InvalidOperationException("The System configuration singleton is missing or invalid.");
		}
		SystemConfig config = configs.Single();
		if (config.BaseCurrencyId == Guid.Empty || config.AmountPrecision is < 0 or > 4 || config.RatePrecision is < 0 or > 4)
		{
			throw new InvalidOperationException("The report currency or precision configuration is invalid.");
		}
		ReportCalculationInfo result = new()
		{
			Name = report.Name,
			MetadataInfo = definition.MetadataInfo with { From = command.From, To = to },
			SettingsInfo = new ReportSettingsInfo { AmountPrecision = config.AmountPrecision, RatePrecision = config.RatePrecision }
		};
		List<Guid?>? categories = _selection.Select(
			definition.Category,
			await _unitOfWorkFactory.CreateLocal().CategoryGroupRepo.GetHierarchy(cancellationToken),
			await _unitOfWorkFactory.CreateLocal().CategoryRepo.GetGroupAssignments(cancellationToken),
			cancellationToken);
		List<Guid?>? correspondents = _selection.Select(
			definition.Correspondent,
			await _unitOfWorkFactory.CreateLocal().CorrespondentGroupRepo.GetHierarchy(cancellationToken),
			await _unitOfWorkFactory.CreateLocal().CorrespondentRepo.GetGroupAssignments(cancellationToken),
			cancellationToken);
		List<Guid?>? projects = _selection.Select(
			definition.Project,
			await _unitOfWorkFactory.CreateLocal().ProjectGroupRepo.GetHierarchy(cancellationToken),
			await _unitOfWorkFactory.CreateLocal().ProjectRepo.GetGroupAssignments(cancellationToken),
			cancellationToken);
		List<ReportAccountInfo> accounts = categories?.Count == 0 || correspondents?.Count == 0 || projects?.Count == 0
			? new() : await _unitOfWorkFactory.CreateLocal().AccountRepo.GetForReport(
				categories,
				correspondents,
				projects,
				cancellationToken);
		HashSet<Guid> currencyIds = accounts.Select(account => account.CurrencyId).ToHashSet();
		currencyIds.Add(config.BaseCurrencyId);
		ICollection<Currency> currencies = await _unitOfWorkFactory.CreateLocal().CurrencyRepo.GetAll(cancellationToken);
		foreach (Currency currency in currencies.Where(currency => currency.DeleteRevision == null && currencyIds.Contains(currency.Id))
			.OrderBy(currency => currency.Order).ThenBy(currency => currency.Id))
		{
			result.Currencies.Add(new ReportCurrencyInfo { CurrencyId = currency.Id, Code = currency.Code, IsBase = currency.Id == config.BaseCurrencyId });
		}
		if (result.Currencies.Count != currencyIds.Count)
		{
			throw new InvalidOperationException("A report currency is missing or deleted.");
		}
		List<Guid> accountIds = accounts.Select(account => account.AccountId).ToList();
		DateTime? first = accounts.Count == 0 ? null : await _unitOfWorkFactory.CreateLocal().TransactionEntryRepo.GetFirstConfirmedDate(accountIds, cancellationToken);
		DateOnly? firstDate = first.HasValue ? DateOnly.FromDateTime(DateTime.SpecifyKind(first.Value, DateTimeKind.Utc).ToLocalTime()) : null;
		result.MetadataInfo.From ??= firstDate;
		if (!firstDate.HasValue || result.MetadataInfo.From > to || firstDate > to)
		{
			result.Warnings.Add("No matching data.");
			return result;
		}
		DateOnly from = result.MetadataInfo.From!.Value;
		DateTime start = Midnight(from);
		DateTime? before = to == DateOnly.MaxValue ? null : Midnight(to.AddDays(1));
		List<ReportAccountBalanceInfo> opening = await _unitOfWorkFactory.CreateLocal().TransactionEntryRepo.GetOpeningForReport(
			accountIds,
			start,
			cancellationToken);
		List<ReportEntryInfo> entries = await _unitOfWorkFactory.CreateLocal().TransactionEntryRepo.GetEntriesForReport(
			accountIds,
			start,
			before,
			cancellationToken);
		List<(DateOnly Start, DateOnly End)> periods = CreatePeriods(
			from,
			to,
			result.MetadataInfo.Period,
			cancellationToken);
		DateOnly openingDate = from == DateOnly.MinValue ? from : from.AddDays(-1);
		Dictionary<(Guid CurrencyId, DateOnly Date), decimal> rates = new();
		Dictionary<Guid, ReportAccountInfo> byAccount = accounts.ToDictionary(account => account.AccountId);
		Guid Key(ReportAccountInfo account) => (result.MetadataInfo.Grouping switch
		{
			ReportGrouping.Category => account.CategoryId,
			ReportGrouping.Correspondent => account.CorrespondentId,
			ReportGrouping.Project => account.ProjectId,
			_ => throw new InvalidReportDefinitionException("The report grouping is invalid.")
		}) ?? Guid.Empty;
		ILookup<Guid, ReportEntryInfo> entryGroups = entries.ToLookup(entry => Key(byAccount[entry.AccountId]));
		Dictionary<Guid, decimal> openingByAccount = opening.ToDictionary(balance => balance.AccountId, balance => balance.Amount);
		List<IGrouping<Guid, ReportAccountInfo>> included = accounts.GroupBy(Key).Where(group => entryGroups[group.Key].Any() ||
		                                                                                         group.GroupBy(account => account.CurrencyId).Any(currency => currency.Sum(account => openingByAccount.GetValueOrDefault(account.AccountId)) != 0m)).ToList();
		if (included.Count == 0)
		{
			result.Warnings.Add("No matching data.");
			return result;
		}
		if (result.MetadataInfo.Type == ReportType.Balance)
		{
			rates = await LoadRates(
				result,
				new[] { openingDate }.Concat(periods.Select(period => period.End)).ToList(),
				cancellationToken);
		}
		List<(Guid Id, string Name)> labels = await GetLabels(result.MetadataInfo.Grouping, cancellationToken);
		Dictionary<Guid, int> order = labels.Select((label, index) => (label.Id, index)).ToDictionary(item => item.Id, item => item.index);
		foreach (IGrouping<Guid, ReportAccountInfo> group in included.OrderBy(group => group.Key == Guid.Empty ? -1 : order.GetValueOrDefault(group.Key, int.MaxValue)))
		{
			cancellationToken.ThrowIfCancellationRequested();
			string label = group.Key == Guid.Empty ? "Unassigned" : labels.FirstOrDefault(label => label.Id == group.Key).Name
				?? throw new InvalidOperationException("A report classification is missing or deleted.");
			ReportTableInfo table = new() { Type = ReportTableType.Classification, ClassificationId = group.Key == Guid.Empty ? null : group.Key, Label = label };
			BuildTable(
				result,
				table,
				group.ToList(),
				entryGroups[group.Key].ToList(),
				openingByAccount,
				periods,
				openingDate,
				rates,
				cancellationToken);
			result.Tables.Add(table);
		}
		AddCombined(result, cancellationToken);
		return result;
	}

	private DateTime Midnight(DateOnly date) => date.ToDateTime(TimeOnly.MinValue, DateTimeKind.Local).ToUniversalTime();

	private List<(DateOnly Start, DateOnly End)> CreatePeriods(
		DateOnly from,
		DateOnly to,
		ReportPeriod period,
		CancellationToken cancellationToken)
	{
		List<(DateOnly Start, DateOnly End)> result = new();
		DateOnly start = from;
		while (true)
		{
			cancellationToken.ThrowIfCancellationRequested();
			int days = period switch
			{
				ReportPeriod.Day => 0,
				ReportPeriod.Week => 6 - ((int)start.DayOfWeek + 6) % 7,
				ReportPeriod.Month => DateTime.DaysInMonth(start.Year, start.Month) - start.Day,
				ReportPeriod.Year => new DateOnly(
					start.Year,
					12,
					31).DayNumber - start.DayNumber,
				_ => throw new InvalidReportDefinitionException("The report period is invalid.")
			};
			DateOnly end = start.AddDays(Math.Min(days, to.DayNumber - start.DayNumber));
			result.Add((start, end));
			if (end == to)
			{
				return result;
			}
			start = end.AddDays(1);
		}
	}

	private async Task<Dictionary<(Guid CurrencyId, DateOnly Date), decimal>> LoadRates(
		ReportCalculationInfo result,
		List<DateOnly> dates,
		CancellationToken cancellationToken)
	{
		List<Guid> ids = result.Currencies.Where(currency => !currency.IsBase).Select(currency => currency.CurrencyId).ToList();
		ICollection<CurrencyRate> source = ids.Count == 0 ? new List<CurrencyRate>() : await _unitOfWorkFactory.CreateLocal().CurrencyRateRepo.GetForReport(
			ids,
			dates[^1],
			cancellationToken);
		Dictionary<Guid, CurrencyRate[]> byCurrency = source.GroupBy(rate => rate.CurrencyId)
			.ToDictionary(group => group.Key, group => group.OrderBy(rate => rate.Date).ToArray());
		Dictionary<Guid, int> positions = ids.ToDictionary(id => id, _ => -1);
		Dictionary<(Guid, DateOnly), decimal> resultRates = new();
		foreach (DateOnly date in dates)
		{
			cancellationToken.ThrowIfCancellationRequested();
			ReportRateRowInfo row = new() { Date = date };
			foreach (ReportCurrencyInfo currency in result.Currencies)
			{
				decimal rate = 1m;
				if (!currency.IsBase)
				{
					CurrencyRate[] available = byCurrency.GetValueOrDefault(currency.CurrencyId) ?? [];
					int position = positions[currency.CurrencyId];
					while (position + 1 < available.Length && available[position + 1].Date <= date)
					{
						position++;
					}
					positions[currency.CurrencyId] = position;
					CurrencyRate selected = (position >= 0 ? available[position] : available.FirstOrDefault(rate => rate.IsInitial))
						?? throw new InvalidOperationException("A report currency has no applicable or initial rate.");
					rate = Math.Round(
						selected.Rate,
						result.SettingsInfo.RatePrecision,
						MidpointRounding.ToEven);
					if (rate <= 0m)
					{
						throw new InvalidOperationException("A report currency rate must be positive.");
					}
					row.Rates.Add(new ReportRateInfo { CurrencyId = currency.CurrencyId, Rate = rate });
				}
				resultRates[(currency.CurrencyId, date)] = rate;
			}
			if (row.Rates.Count > 0)
			{
				result.Rates.Add(row);
			}
		}
		return resultRates;
	}

	private void BuildTable(
		ReportCalculationInfo result,
		ReportTableInfo table,
		List<ReportAccountInfo> accounts,
		List<ReportEntryInfo> entries,
		Dictionary<Guid, decimal> opening,
		List<(DateOnly Start, DateOnly End)> periods,
		DateOnly openingDate,
		Dictionary<(Guid CurrencyId, DateOnly Date), decimal> rates,
		CancellationToken cancellationToken)
	{
		Dictionary<Guid, Guid> accountCurrencies = accounts.ToDictionary(account => account.AccountId, account => account.CurrencyId);
		Dictionary<Guid, decimal> balances = accounts.ToDictionary(account => account.AccountId, account => opening.GetValueOrDefault(account.AccountId));
		Dictionary<Guid, decimal> amounts = result.Currencies.ToDictionary(currency => currency.CurrencyId, _ => 0m);
		foreach (ReportAccountInfo account in accounts)
		{
			amounts[account.CurrencyId] += balances[account.AccountId];
		}
		bool balance = result.MetadataInfo.Type == ReportType.Balance;
		ReportRowInfo openingRow = CreateRow(result, amounts);
		openingRow.Type = ReportRowType.OpeningBalance;
		if (balance)
		{
			ValueBalance(
				openingRow,
				openingDate,
				rates,
				result.SettingsInfo.AmountPrecision);
		}
		table.Rows.Add(openingRow);
		Dictionary<Guid, decimal> total = result.Currencies.ToDictionary(currency => currency.CurrencyId, _ => 0m);
		decimal totalBase = 0m;
		int next = 0;
		foreach ((DateOnly Start, DateOnly End) period in periods)
		{
			cancellationToken.ThrowIfCancellationRequested();
			DateTime? before = period.End == DateOnly.MaxValue ? null : Midnight(period.End.AddDays(1));
			Dictionary<Guid, decimal> movement = result.Currencies.ToDictionary(currency => currency.CurrencyId, _ => 0m);
			decimal baseAmount = 0m;
			int previous = next;
			while (next < entries.Count && (!before.HasValue || entries[next].DateTime < before.Value))
			{
				cancellationToken.ThrowIfCancellationRequested();
				ReportEntryInfo entry = entries[next++];
				Guid currency = accountCurrencies[entry.AccountId];
				amounts[currency] += entry.CumulativeAmount - balances[entry.AccountId];
				balances[entry.AccountId] = entry.CumulativeAmount;
				if (!balance)
				{
					movement[currency] += entry.Amount;
					baseAmount += Math.Round(
						entry.Amount * entry.Rate,
						result.SettingsInfo.AmountPrecision,
						MidpointRounding.ToEven);
				}
			}
			foreach (ReportCurrencyInfo currency in result.Currencies)
			{
				total[currency.CurrencyId] += movement[currency.CurrencyId];
			}
			totalBase += baseAmount;
			if (!balance && result.MetadataInfo.HideEmptyPeriods == true && previous == next)
			{
				continue;
			}
			ReportRowInfo row = CreateRow(result, balance ? amounts : movement);
			row.Type = ReportRowType.Period;
			row.Start = balance ? null : period.Start;
			row.End = period.End;
			row.BaseAmount = baseAmount;
			if (balance)
			{
				ValueBalance(
					row,
					period.End,
					rates,
					result.SettingsInfo.AmountPrecision);
			}
			table.Rows.Add(row);
		}
		if (!balance)
		{
			ReportRowInfo totalRow = CreateRow(result, total);
			totalRow.Type = ReportRowType.TotalTurnover;
			totalRow.BaseAmount = totalBase;
			table.Rows.Add(totalRow);
			ReportRowInfo closing = CreateRow(result, amounts);
			closing.Type = ReportRowType.ClosingBalance;
			table.Rows.Add(closing);
		}
	}

	private ReportRowInfo CreateRow(ReportCalculationInfo result, Dictionary<Guid, decimal> amounts)
	{
		ReportRowInfo row = new();
		foreach (ReportCurrencyInfo currency in result.Currencies)
		{
			row.Amounts.Add(new ReportAmountInfo { CurrencyId = currency.CurrencyId, Amount = amounts[currency.CurrencyId] });
		}
		return row;
	}

	private void ValueBalance(
		ReportRowInfo row,
		DateOnly date,
		Dictionary<(Guid CurrencyId, DateOnly Date), decimal> rates,
		int precision)
	{
		row.BaseAmount = row.Amounts.Sum(amount => Math.Round(
			amount.Amount * rates[(amount.CurrencyId, date)],
			precision,
			MidpointRounding.ToEven));
	}

	private void AddCombined(ReportCalculationInfo result, CancellationToken cancellationToken)
	{
		ReportTableInfo table = new()
		{
			Type = ReportTableType.Combined,
			Label = result.MetadataInfo.Grouping switch
			{
				ReportGrouping.Category => "All Categories",
				ReportGrouping.Correspondent => "All Correspondents",
				_ => "All Projects"
			}
		};
		foreach (IGrouping<(ReportRowType Type, DateOnly? Start, DateOnly? End), ReportRowInfo> group in result.Tables.SelectMany(table => table.Rows).GroupBy(row => (row.Type, row.Start, row.End))
			.OrderBy(group => group.Key.Type).ThenBy(group => group.Key.End))
		{
			cancellationToken.ThrowIfCancellationRequested();
			ReportRowInfo row = new() { Type = group.Key.Type, Start = group.Key.Start, End = group.Key.End };
			row.BaseAmount = group.First().BaseAmount.HasValue ? group.Sum(item => item.BaseAmount!.Value) : null;
			Dictionary<Guid, decimal> amounts = group.SelectMany(item => item.Amounts).GroupBy(amount => amount.CurrencyId)
				.ToDictionary(currency => currency.Key, currency => currency.Sum(amount => amount.Amount));
			foreach (ReportCurrencyInfo currency in result.Currencies)
			{
				row.Amounts.Add(new ReportAmountInfo { CurrencyId = currency.CurrencyId, Amount = amounts[currency.CurrencyId] });
			}
			table.Rows.Add(row);
		}
		result.Tables.Add(table);
	}

	private async Task<List<(Guid Id, string Name)>> GetLabels(ReportGrouping grouping, CancellationToken cancellationToken)
	{
		List<(Guid Id, Guid ParentId, int Order)> groups;
		List<(Guid Id, Guid GroupId, int Order, string Name)> elements;
		switch (grouping)
		{
			case ReportGrouping.Category:
				groups = (await _unitOfWorkFactory.CreateLocal().CategoryGroupRepo.GetAll(cancellationToken)).Where(item => item.DeleteRevision == null)
					.Select(item => (item.Id, item.ParentId, item.Order)).ToList();
				elements = (await _unitOfWorkFactory.CreateLocal().CategoryRepo.GetAll(cancellationToken)).Where(item => item.DeleteRevision == null)
					.Select(item => (item.Id, item.GroupId, item.Order, item.Name)).ToList();
				break;
			case ReportGrouping.Correspondent:
				groups = (await _unitOfWorkFactory.CreateLocal().CorrespondentGroupRepo.GetAll(cancellationToken)).Where(item => item.DeleteRevision == null)
					.Select(item => (item.Id, item.ParentId, item.Order)).ToList();
				elements = (await _unitOfWorkFactory.CreateLocal().CorrespondentRepo.GetAll(cancellationToken)).Where(item => item.DeleteRevision == null)
					.Select(item => (item.Id, item.GroupId, item.Order, item.Name)).ToList();
				break;
			default:
				groups = (await _unitOfWorkFactory.CreateLocal().ProjectGroupRepo.GetAll(cancellationToken)).Where(item => item.DeleteRevision == null)
					.Select(item => (item.Id, item.ParentId, item.Order)).ToList();
				elements = (await _unitOfWorkFactory.CreateLocal().ProjectRepo.GetAll(cancellationToken)).Where(item => item.DeleteRevision == null)
					.Select(item => (item.Id, item.GroupId, item.Order, item.Name)).ToList();
				break;
		}
		ILookup<Guid, (Guid Id, Guid ParentId, int Order)> children = groups.Where(group => group.Id != group.ParentId).OrderBy(group => group.Order).ThenBy(group => group.Id).ToLookup(group => group.ParentId);
		ILookup<Guid, (Guid Id, Guid GroupId, int Order, string Name)> members = elements.OrderBy(element => element.Order).ThenBy(element => element.Id).ToLookup(element => element.GroupId);
		List<(Guid, string)> result = new();
		HashSet<Guid> visited = new();
		void Visit(Guid id)
		{
			cancellationToken.ThrowIfCancellationRequested();
			if (!visited.Add(id))
			{
				throw new InvalidOperationException("The classification hierarchy contains a cycle.");
			}
			foreach ((Guid Id, Guid ParentId, int Order) child in children[id])
			{
				Visit(child.Id);
			}
			result.AddRange(members[id].Select(element => (element.Id, element.Name)));
		}
		foreach ((Guid Id, Guid ParentId, int Order) root in groups.Where(group => group.Id == group.ParentId).OrderBy(group => group.Order).ThenBy(group => group.Id))
		{
			Visit(root.Id);
		}
		return result;
	}
}
