using Business.Contracts.Services.Reports;
using Business.Contracts.Services.Trees;
using Business.Contracts.Services;
using Business.Impl;
using Business.Models.Constants;
using Business.Models.Entities;
using Business.Models.Entities.Reporting;
using Business.Models.Enums;
using DataAccess.Contracts;
using DataAccess.Contracts.Dtos.Reporting;
using DataAccess.EntityFramework;
using DataAccess.EntityFramework.SqLite;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using Shared.Impl;

namespace UnitTests.EntityFramework.SqLite;

/// <summary>
/// Verifies report catalog services and lightweight SQLite projections.
/// Uses the production DAL and isolated temporary SQLite databases for every test.
/// Loads the shared schema and fixtures with foreign keys enabled.
/// Report groups and reports round-trip through detached repository calls.
/// Group merging retains instructions and updates catalog tracking.
/// Full editor writes and soft deletion retain opaque instructions.
/// Removing Json from the temporary schema proves tree column exclusion.
/// No existing user database is opened, migrated or replaced.
/// </summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1001", Justification = "NUnit TearDown disposes the database lifetime connection after each test.")]
[TestFixture(Category = "Local")]
public sealed class ReportCatalogTests
{
	private ServiceProvider _provider = null!;
	private string _directory = null!;
	private SqliteConnection _lifetime = null!;

	[SetUp]
	public async Task SetUp()
	{
		_directory = Directory.CreateTempSubdirectory("dehb-local-tests-").FullName;
		string connectionString = $"Data Source={Path.Combine(_directory, SeededLocal.LocalFileName)};Pooling=False";
		_lifetime = new SqliteConnection(connectionString);
		await _lifetime.OpenAsync();
		ServiceCollection services = new();
		services.AddSharedModule();
		services.AddBusinessModule();
		IConfiguration configuration = new ConfigurationBuilder().AddInMemoryCollection(
			new Dictionary<string, string?> { [StorageValues.LocalDirectoryConfigurationKey] = _directory }).Build();
		services.AddSingleton<IConfiguration>(configuration);
		services.AddEntityFrameworkSqLiteModule();
		services.SelectSeededLocal();
		_provider = services.BuildServiceProvider(true);
		foreach (string file in new[] { "001-schema.sql", "002-initial-data.sql", "003-test-data.sql" })
		{
			await using SqliteCommand command = _lifetime.CreateCommand();
			command.CommandText = await File.ReadAllTextAsync(Path.Combine(TestContext.CurrentContext.TestDirectory, "SqlAssets", file));
			await command.ExecuteNonQueryAsync();
		}
	}

	[TearDown]
	public void TearDown()
	{
		_provider?.Dispose();
		_lifetime?.Dispose();
		Directory.Delete(_directory, true);
	}

	[Test]
	public async Task Trees_DoNotReadJsonColumnAndExcludeDeletedReports()
	{
		Guid liveId;
		Guid deletedId;
		using (IServiceScope scope = _provider.CreateScope())
		{
			IReportService reports = scope.ServiceProvider.GetRequiredService<IReportService>();
			liveId = await reports.Add(new ReportParam { GroupId = RootsIds.ReportGroupId, Name = "Visible", Json = "instructions" });
			deletedId = await reports.Add(new ReportParam { GroupId = RootsIds.ReportGroupId, Name = "Deleted", Json = "instructions" });
			await reports.Delete(deletedId);
		}
		await using (SqliteCommand command = _lifetime.CreateCommand())
		{
			command.CommandText = "ALTER TABLE Report DROP COLUMN Json";
			await command.ExecuteNonQueryAsync();
		}
		using (IServiceScope scope = _provider.CreateScope())
		{
			IReportGroupService groups = scope.ServiceProvider.GetRequiredService<IReportGroupService>();
			ReportTreeInfo tree = await groups.GetReportsTree();
			Assert.That(tree.Elements.Any(item => item.Id == liveId), Is.True);
			Assert.That(tree.Elements.Any(item => item.Id == deletedId), Is.False);
			Assert.That(tree.Groups.Count(item => item.Id == RootsIds.ReportGroupId), Is.EqualTo(1));
			TreeInfo sharedTree = await groups.GetTree();
			Assert.That(sharedTree.Elements.Select(item => item.Id), Is.EquivalentTo(tree.Elements.Select(item => item.Id)));
		}
	}

	[Test]
	public async Task GroupMerge_PreservesJsonAndCommitsHierarchyAndTracking()
	{
		Guid groupId;
		Guid reportId;
		const string json = "  untouched instructions  ";
		using (IServiceScope scope = _provider.CreateScope())
		{
			IReportGroupService groups = scope.ServiceProvider.GetRequiredService<IReportGroupService>();
			groupId = await groups.Add(new GroupParam { ParentId = RootsIds.ReportGroupId, Name = "Source" });
			IReportService reports = scope.ServiceProvider.GetRequiredService<IReportService>();
			reportId = await reports.Add(new ReportParam { GroupId = groupId, Name = "Report", Json = json });
		}
		using (IServiceScope scope = _provider.CreateScope())
		{
			await scope.ServiceProvider.GetRequiredService<IReportGroupService>().CombineGroups(RootsIds.ReportGroupId, groupId);
		}
		using (IServiceScope scope = _provider.CreateScope())
		{
			IAppUnitOfWork unit = scope.ServiceProvider.GetRequiredService<IUnitOfWorkFactory>().CreateLocal();
			Report saved = (await unit.ReportRepo.GetById(reportId))!;
			Assert.That(saved.Json, Is.EqualTo(json));
			Assert.That(saved.GroupId, Is.EqualTo(RootsIds.ReportGroupId));
			Assert.That(saved.ModificationType.HasFlag(ModificationType.Content | ModificationType.Order), Is.True);
			Assert.That((await unit.ReportGroupRepo.GetById(groupId))!.DeleteRevision, Is.EqualTo(0));
		}
	}

	[Test]
	public async Task FullEditor_RoundTripsUpdatedJsonAndDeletePreservesInstructions()
	{
		Guid id;
		using (IServiceScope scope = _provider.CreateScope())
		{
			id = await scope.ServiceProvider.GetRequiredService<IReportService>().Add(new ReportParam
			{
				GroupId = RootsIds.ReportGroupId, Name = "Report", Json = "initial"
			});
		}
		using (IServiceScope scope = _provider.CreateScope())
		{
			await scope.ServiceProvider.GetRequiredService<IReportService>().Update(id, new ReportParam
			{
				GroupId = RootsIds.ReportGroupId, Name = "Changed", Json = "changed", IsFavorite = true
			});
		}
		using (IServiceScope scope = _provider.CreateScope())
		{
			IReportService reports = scope.ServiceProvider.GetRequiredService<IReportService>();
			ReportInfo saved = await reports.GetById(id);
			Assert.That((saved.Name, saved.Json, saved.IsFavorite), Is.EqualTo(("Changed", "changed", true)));
			await reports.Delete(id);
		}
		using (IServiceScope scope = _provider.CreateScope())
		{
			Report saved = (await scope.ServiceProvider.GetRequiredService<IUnitOfWorkFactory>().CreateLocal().ReportRepo.GetById(id))!;
			Assert.That(saved.Json, Is.EqualTo("changed"));
			Assert.That(saved.DeleteRevision, Is.EqualTo(0));
		}
	}

	[Test]
	public async Task MembershipProjections_ReturnOnlyLiveIdsAndLinksWithoutContentColumns()
	{
		Guid groupId = Guid.NewGuid();
		Guid deletedGroupId = Guid.NewGuid();
		Guid reportId = Guid.NewGuid();
		Guid deletedReportId = Guid.NewGuid();
		using (IServiceScope scope = _provider.CreateScope())
		{
			IAppUnitOfWork unit = scope.ServiceProvider.GetRequiredService<IUnitOfWorkFactory>().CreateLocal();
			unit.ReportGroupRepo.Add(new ReportGroup { Id = groupId, ParentId = RootsIds.ReportGroupId, Name = "Live" });
			unit.ReportGroupRepo.Add(new ReportGroup { Id = deletedGroupId, ParentId = RootsIds.ReportGroupId, Name = "Deleted", DeleteRevision = 0 });
			unit.ReportRepo.Add(new Report { Id = reportId, GroupId = groupId, Name = "Live", Json = "instructions" });
			unit.ReportRepo.Add(new Report { Id = deletedReportId, GroupId = groupId, Name = "Deleted", Json = "instructions", DeleteRevision = 0 });
			await unit.SaveChanges();
		}
		await using (SqliteCommand command = _lifetime.CreateCommand())
		{
			command.CommandText = "ALTER TABLE Report DROP COLUMN Json; ALTER TABLE Report DROP COLUMN Description; ALTER TABLE ReportGroup DROP COLUMN Description;";
			await command.ExecuteNonQueryAsync();
		}
		using (IServiceScope scope = _provider.CreateScope())
		{
			IAppUnitOfWork unit = scope.ServiceProvider.GetRequiredService<IUnitOfWorkFactory>().CreateLocal();
			List<(Guid Id, Guid ParentId)> groups = await unit.ReportGroupRepo.GetHierarchy();
			List<(Guid Id, Guid GroupId)> elements = await unit.ReportRepo.GetGroupAssignments();
			Assert.That(groups, Does.Contain((RootsIds.ReportGroupId, RootsIds.ReportGroupId)));
			Assert.That(groups, Does.Contain((groupId, RootsIds.ReportGroupId)));
			Assert.That(groups.Any(item => item.Id == deletedGroupId), Is.False);
			Assert.That(elements, Does.Contain((reportId, groupId)));
			Assert.That(elements.Any(item => item.Id == deletedReportId), Is.False);
		}
	}

	[Test]
	public async Task PreparationReads_FilterClassificationsAndEligibleHistoryInDatabase()
	{
		Guid accountId = Guid.NewGuid();
		Guid categoryId = Guid.NewGuid();
		DateTime expected = DateTime.SpecifyKind(DateTime.Parse("2020-01-03", System.Globalization.CultureInfo.InvariantCulture), DateTimeKind.Utc);
		using (IServiceScope scope = _provider.CreateScope())
		{
			IAppUnitOfWork unit = scope.ServiceProvider.GetRequiredService<IUnitOfWorkFactory>().CreateLocal();
			Guid currencyId = (await unit.CurrencyRepo.GetAll()).First().Id;
			unit.CategoryRepo.Add(new Business.Models.Entities.Category { Id = categoryId, GroupId = RootsIds.CategoryGroupId, Name = "Preparation category" });
			unit.AccountRepo.Add(new Business.Models.Entities.Account { Id = accountId, GroupId = RootsIds.AccountGroupId, CurrencyId = currencyId, CategoryId = categoryId, Name = "Preparation account" });
			for (int index = 0; index < 3; index++)
			{
				Guid transactionId = Guid.NewGuid();
				unit.TransactionRepo.Add(new Business.Models.Entities.Transaction
				{
					Id = transactionId, DateTime = expected.AddDays(index - 2),
					State = index == 0 ? TransactionState.Draft : TransactionState.Confirmed,
					DeleteRevision = index == 1 ? 0 : null
				});
				unit.TransactionEntryRepo.Add(new Business.Models.Entities.TransactionEntry
				{
					Id = Guid.NewGuid(), TransactionId = transactionId, AccountId = accountId,
					Transaction = null!, Account = null!,
					Amount = 1, Rate = 1, CumulativeAmount = 1
				});
			}
			await unit.SaveChanges();
		}
		using (IServiceScope scope = _provider.CreateScope())
		{
			IAppUnitOfWork unit = scope.ServiceProvider.GetRequiredService<IUnitOfWorkFactory>().CreateLocal();
			List<Guid> ids = await unit.AccountRepo.GetIdsByClassifications(
				new List<Guid?> { categoryId },
				new List<Guid?> { null },
				new List<Guid?> { null });
			Assert.That(ids, Is.EqualTo(new[] { accountId }));
			List<Guid> unfiltered = await unit.AccountRepo.GetIdsByClassifications(
				null,
				null,
				null);
			Assert.That(unfiltered, Does.Contain(accountId));
			List<Guid> emptySelection = await unit.AccountRepo.GetIdsByClassifications(
				new List<Guid?>(),
				null,
				null);
			Assert.That(emptySelection, Is.Empty);
			Assert.That(await unit.TransactionEntryRepo.GetFirstConfirmedDate(ids), Is.EqualTo(expected));
			Assert.That(await unit.TransactionEntryRepo.GetFirstConfirmedDate(new List<Guid> { Guid.NewGuid() }), Is.Null);
			Assert.That(await unit.AccountRepo.GetIdsByClassifications(
				new List<Guid?> { categoryId },
				new List<Guid?> { Guid.NewGuid() },
				new List<Guid?> { null }), Is.Empty);
			Account account = (await unit.AccountRepo.GetById(accountId))!;
			account.DeleteRevision = 0;
			unit.AccountRepo.Update(account);
			await unit.SaveChanges();
			Assert.That(await unit.AccountRepo.GetIdsByClassifications(
				new List<Guid?> { categoryId },
				new List<Guid?> { null },
				new List<Guid?> { null }), Is.Empty);
		}
	}

	[Test]
	public async Task CalculationReads_UseScalarOpeningAndOrderedRangeProjections()
	{
		Guid accountId = Guid.NewGuid();
		Guid emptyAccountId = Guid.NewGuid();
		Guid currencyId;
		DateTime date = DateTime.SpecifyKind(DateTime.Parse("2026-09-10", System.Globalization.CultureInfo.InvariantCulture), DateTimeKind.Utc);
		using (IServiceScope scope = _provider.CreateScope())
		{
			IAppUnitOfWork unit = scope.ServiceProvider.GetRequiredService<IUnitOfWorkFactory>().CreateLocal();
			currencyId = (await unit.CurrencyRepo.GetAll()).First().Id;
			foreach (Guid id in new[] { accountId, emptyAccountId })
			{
				unit.AccountRepo.Add(new Business.Models.Entities.Account { Id = id, GroupId = RootsIds.AccountGroupId, CurrencyId = currencyId, Name = "Calculation account" });
			}
			for (int index = 0; index < 4; index++)
			{
				Guid transactionId = Guid.Parse($"ffffffff-ffff-ffff-ffff-{index:D12}");
				unit.TransactionRepo.Add(new Business.Models.Entities.Transaction
				{
					Id = transactionId, DateTime = index < 2 ? date : date.AddDays(1),
					State = index == 2 ? TransactionState.Draft : TransactionState.Confirmed,
					DeleteRevision = index == 3 ? 0 : null
				});
				for (int position = 0; position < 2; position++)
				{
					unit.TransactionEntryRepo.Add(new Business.Models.Entities.TransactionEntry
					{
						Id = Guid.NewGuid(), TransactionId = transactionId, AccountId = accountId,
						Transaction = null!, Account = null!, Position = position,
						Amount = 1, Rate = 2, CumulativeAmount = index * 2 + position + 1
					});
				}
			}
			await unit.SaveChanges();
		}
		using (IServiceScope scope = _provider.CreateScope())
		{
			IAppUnitOfWork unit = scope.ServiceProvider.GetRequiredService<IUnitOfWorkFactory>().CreateLocal();
			List<Guid> ids = [accountId, emptyAccountId];
			List<ReportAccountInfo> accounts = await unit.AccountRepo.GetForReport(
				null,
				new List<Guid?> { null },
				null);
			Assert.That(accounts.Single(account => account.AccountId == accountId).CurrencyId, Is.EqualTo(currencyId));
			List<ReportAccountBalanceInfo> opening = await unit.TransactionEntryRepo.GetOpeningForReport(ids, date.AddDays(2));
			Assert.That(opening.Single(account => account.AccountId == accountId).Amount, Is.EqualTo(4));
			Assert.That(opening.Single(account => account.AccountId == emptyAccountId).Amount, Is.Zero);
			List<ReportAccountBalanceInfo> before = await unit.TransactionEntryRepo.GetOpeningForReport(ids, date);
			Assert.That(before.All(account => account.Amount == 0), Is.True);
			List<ReportEntryInfo> entries = await unit.TransactionEntryRepo.GetEntriesForReport(
				ids,
				date,
				date.AddDays(2));
			Assert.That(entries.Select(entry => entry.CumulativeAmount), Is.EqualTo(new decimal[] { 1, 2, 3, 4 }));
			Assert.That(entries.All(entry => entry.Amount == 1 && entry.Rate == 2), Is.True);
			List<ReportEntryInfo> excluded = await unit.TransactionEntryRepo.GetEntriesForReport(
				ids,
				date.AddDays(-1),
				date);
			Assert.That(excluded, Is.Empty);
			ICollection<CurrencyRate> rates = await unit.CurrencyRateRepo.GetForReport(new List<Guid> { currencyId }, DateOnly.FromDateTime(date));
			Assert.That(rates, Is.Not.Empty);
			Assert.That(rates.All(rate => rate.CurrencyId == currencyId && rate.DeleteRevision == null && rate.Date <= DateOnly.FromDateTime(date)), Is.True);
		}
	}
}
