using Business.Models.Entities.Synchronizations;
using Business.Contracts.Services;
using Business.Contracts.Utils.Models;
using Business.Impl;
using Business.Models.Constants;
using Business.Models.Entities;
using Business.Models.Entities.Config;
using Business.Models.Entities.Reporting;
using Business.Models.Enums;
using DataAccess.Contracts;
using DataAccess.EntityFramework;
using DataAccess.EntityFramework.SqLite;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using Shared.Impl;
using System.Text.Json;
using Business.Contracts.Services.Currencies;

namespace UnitTests.EntityFramework.SqLite;

/// <summary>
/// Verifies the fresh SQLite scripts against the current persistence model.
/// Uses the production DAL and isolated temporary SQLite databases for every test.
/// Initial and optional sample data must load with foreign keys enabled.
/// Report groups and reports round-trip through detached repository calls.
/// Hierarchy reads preserve loaded parent, child and element relationships.
/// Local naming settings survive writes and are used by Business services.
/// Schema columns are checked against EF metadata to detect script drift.
/// No existing user database is opened, migrated or replaced.
/// </summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1001", Justification = "NUnit TearDown disposes the database lifetime connection after each test.")]
[TestFixture(Category = "Local")]
public sealed class CatalogSchemaTests
{
	private static readonly Guid EuroId = new("01dc443b-58ac-4728-889f-31640342a6b0");
	private ServiceProvider _provider = null!;
	private string _directory = null!;
	private SqliteConnection _lifetime = null!;

	[SetUp]
	public async Task SetUp()
	{
		_directory = Directory.CreateTempSubdirectory("dehb-local-tests-").FullName;
		string connectionString = $"Data Source={Path.Combine(_directory, StorageValues.LocalFileName)};Pooling=False";
		_lifetime = new SqliteConnection(connectionString);
		await _lifetime.OpenAsync();
		ServiceCollection services = new();
		services.AddSharedModule();
		services.AddBusinessModule();
		IConfiguration configuration = new ConfigurationBuilder().AddInMemoryCollection(
			new Dictionary<string, string?> { [StorageValues.LocalDirectoryConfigurationKey] = _directory }).Build();
		services.AddLocalDataAccessSqLiteModule(configuration);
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
	public async Task Scripts_MatchEfColumnsAndSeedAllRoots()
	{
		using IServiceScope scope = _provider.CreateScope();
		AppDbContext context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
		foreach (ITable table in context.Model.GetRelationalModel().Tables)
		{
			await using SqliteCommand command = _lifetime.CreateCommand();
			command.CommandText = $"PRAGMA table_info(\"{table.Name}\");";
			await using SqliteDataReader reader = await command.ExecuteReaderAsync();
			Dictionary<string, (string Type, bool Nullable)> columns = new();
			while (await reader.ReadAsync())
			{
				columns.Add(reader.GetString(1), (reader.GetString(2), reader.GetInt32(3) == 0));
			}
			Assert.That(columns.Keys, Is.EquivalentTo(table.Columns.Select(column => column.Name)), table.Name);
			foreach (IColumn column in table.Columns)
			{
				Assert.That(columns[column.Name], Is.EqualTo((column.StoreType, column.IsNullable)), $"{table.Name}.{column.Name}");
			}
		}
		IAppUnitOfWork unit = scope.ServiceProvider.GetRequiredService<IAppUnitOfWork>();
		Assert.Multiple(() =>
		{
			Assert.That(Roots.IsRoot(RootsIds.ReportGroupId), Is.True);
			Assert.That(Roots.ReportGroup.Parent, Is.SameAs(Roots.ReportGroup));
			Assert.That(Roots.ReportGroup.Children, Is.Empty);
		});
		Assert.That((await unit.AccountGroupRepo.GetById(RootsIds.AccountGroupId))!.ParentId, Is.EqualTo(RootsIds.AccountGroupId));
		Assert.That((await unit.CategoryGroupRepo.GetById(RootsIds.CategoryGroupId))!.ParentId, Is.EqualTo(RootsIds.CategoryGroupId));
		Assert.That((await unit.CorrespondentGroupRepo.GetById(RootsIds.CorrespondentGroupId))!.ParentId, Is.EqualTo(RootsIds.CorrespondentGroupId));
		Assert.That((await unit.ProjectGroupRepo.GetById(RootsIds.ProjectGroupId))!.ParentId, Is.EqualTo(RootsIds.ProjectGroupId));
		Assert.That((await unit.TemplateGroupRepo.GetById(RootsIds.TemplateGroupId))!.ParentId, Is.EqualTo(RootsIds.TemplateGroupId));
		Assert.That((await unit.ReportGroupRepo.GetById(RootsIds.ReportGroupId))!.ParentId, Is.EqualTo(RootsIds.ReportGroupId));
		await using SqliteCommand check = _lifetime.CreateCommand();
		check.CommandText = "PRAGMA foreign_key_check;";
		Assert.That(await check.ExecuteScalarAsync(), Is.Null);
		check.CommandText = "PRAGMA user_version;";
		Assert.That(await check.ExecuteScalarAsync(), Is.EqualTo(StorageValues.SchemaVersion));
	}

	[TestCase(false)]
	[TestCase(true)]
	public async Task CurrencyAggregateWriteFailureRollsBackAllChanges(bool restore)
	{
		Guid id;
		using (IServiceScope setup = _provider.CreateScope())
		{
			ICurrencyService service = setup.ServiceProvider.GetRequiredService<ICurrencyService>();
			id = await service.Add(EuroId, 40m);
			if (restore)
			{
				await service.Delete(id);
			}
		}
		await using SqliteCommand trigger = _lifetime.CreateCommand();
		trigger.CommandText = "CREATE TRIGGER RejectRateUpdate BEFORE UPDATE ON CurrencyRate BEGIN SELECT RAISE(ABORT, 'Injected rate failure'); END;";
		await trigger.ExecuteNonQueryAsync();
		using (IServiceScope mutation = _provider.CreateScope())
		{
			ICurrencyService service = mutation.ServiceProvider.GetRequiredService<ICurrencyService>();
			Assert.ThrowsAsync<DbUpdateException>(async () =>
			{
				if (restore)
				{
					await service.Add(EuroId, 99m);
				}
				else
				{
					await service.Delete(id);
				}
			});
		}
		using IServiceScope verification = _provider.CreateScope();
		IAppUnitOfWork unit = verification.ServiceProvider.GetRequiredService<IAppUnitOfWork>();
		Assert.That((await unit.CurrencyRepo.GetById(id))!.DeleteRevision is not null, Is.EqualTo(restore));
		CurrencyRate rate = (await unit.CurrencyRateRepo.GetAllByCurrencyId(id)).Single();
		Assert.That(rate.DeleteRevision is not null, Is.EqualTo(restore));
		Assert.That(rate.Rate, Is.EqualTo(40m));
	}

	[TestCase(null)]
	[TestCase(0L)]
	[TestCase(7L)]
	public async Task BeforeCaptureDeletedCurrencyAndAllRatesCanBeRestored(long? revision)
	{
		Guid id;
		using (IServiceScope scope = _provider.CreateScope())
		{
			id = await scope.ServiceProvider.GetRequiredService<ICurrencyService>().Add(EuroId, 40m);
		}
		using (IServiceScope scope = _provider.CreateScope())
		{
			IAppUnitOfWork unit = scope.ServiceProvider.GetRequiredService<IAppUnitOfWork>();
			Currency currency = (await unit.CurrencyRepo.GetById(id))!;
			currency.EditRevision = revision;
			unit.CurrencyRepo.Update(currency);
			unit.CurrencyRateRepo.Add(new CurrencyRate
			{
				Id = Guid.NewGuid(), CurrencyId = id, Currency = currency, Date = new DateOnly(2026, 1, 2), Rate = 42m,
				EditRevision = revision, DeleteRevision = 0, Description = "Previously deleted"
			});
			await unit.SaveChanges();
		}
		using (IServiceScope scope = _provider.CreateScope())
		{
			await scope.ServiceProvider.GetRequiredService<ICurrencyService>().Delete(id);
		}
		Dictionary<Guid, decimal> history;
		using (IServiceScope scope = _provider.CreateScope())
		{
			IAppUnitOfWork unit = scope.ServiceProvider.GetRequiredService<IAppUnitOfWork>();
			history = (await unit.CurrencyRateRepo.GetAllByCurrencyId(id)).ToDictionary(rate => rate.Id, rate => rate.Rate);
			Assert.That(history.Count, Is.EqualTo(2));
			Assert.That((await unit.CurrencyRateRepo.GetAllByCurrencyId(id)).All(rate => rate.DeleteRevision == 0), Is.True);
		}
		using (IServiceScope scope = _provider.CreateScope())
		{
			await scope.ServiceProvider.GetRequiredService<ICurrencyService>().Add(EuroId, 99m);
		}
		using (IServiceScope scope = _provider.CreateScope())
		{
			IAppUnitOfWork unit = scope.ServiceProvider.GetRequiredService<IAppUnitOfWork>();
			ICollection<CurrencyRate> rates = await unit.CurrencyRateRepo.GetAllByCurrencyId(id);
			Assert.That(rates.ToDictionary(rate => rate.Id, rate => rate.Rate), Is.EquivalentTo(history));
			Assert.That(rates.All(rate => rate.DeleteRevision is null), Is.True);
			Currency restored = (await unit.CurrencyRepo.GetById(id))!;
			Assert.That(restored.EditRevision, Is.EqualTo(revision));
			Assert.That(restored.DeleteRevision, Is.Null);
		}
	}

	[TestCase("Account", "CurrencyId", "Currency")]
	[TestCase("TransactionEntry", "AccountId", "Account")]
	[TestCase("TemplateEntry", "AccountId", "Account")]
	[TestCase("SystemConfig", "BaseCurrencyId", "Currency")]
	public async Task ReferencesRestrictHardDeleteInSchemaAndModel(string child, string foreignKey, string parent)
	{
		using IServiceScope scope = _provider.CreateScope();
		AppDbContext context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
		IEntityType entity = context.Model.GetEntityTypes().Single(type => type.GetTableName() == child);
		Assert.That(entity.GetForeignKeys().Single(key => key.Properties.Any(property => property.Name == foreignKey)).DeleteBehavior,
			Is.EqualTo(DeleteBehavior.Restrict));
		await using SqliteCommand command = _lifetime.CreateCommand();
		command.CommandText = $"PRAGMA foreign_key_list(\"{child}\");";
		await using (SqliteDataReader reader = await command.ExecuteReaderAsync())
		{
			bool found = false;
			while (await reader.ReadAsync())
			{
				if (reader.GetString(3) == foreignKey)
				{
					Assert.That(reader.GetString(6), Is.EqualTo("RESTRICT"));
					found = true;
				}
			}
			Assert.That(found, Is.True);
		}
		command.CommandText = $"DELETE FROM \"{parent}\" WHERE Id = (SELECT \"{foreignKey}\" FROM \"{child}\" LIMIT 1);";
		SqliteException? exception = Assert.ThrowsAsync<SqliteException>(async () => await command.ExecuteNonQueryAsync());
		Assert.That(exception!.SqliteErrorCode, Is.EqualTo(19));
		command.CommandText = $"SELECT COUNT(*) FROM \"{child}\";";
		Assert.That((long)(await command.ExecuteScalarAsync())!, Is.GreaterThan(0));
	}

	[Test]
	public async Task Scripts_StoreGuidValuesAsSixteenByteBlobs()
	{
		using IServiceScope scope = _provider.CreateScope();
		AppDbContext context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
		foreach (IEntityType entityType in context.Model.GetEntityTypes())
		{
			StoreObjectIdentifier table = StoreObjectIdentifier.Table(entityType.GetTableName()!, entityType.GetSchema());
			foreach (IProperty property in entityType.GetProperties())
			{
				if ((Nullable.GetUnderlyingType(property.ClrType) ?? property.ClrType) != typeof(Guid))
				{
					continue;
				}
				string column = property.GetColumnName(table)!;
				Assert.That(property.GetColumnType(), Is.EqualTo("BLOB"), $"{table.Name}.{column}");
				await using SqliteCommand command = _lifetime.CreateCommand();
				command.CommandText = $"SELECT COUNT(*) FROM \"{table.Name}\" WHERE \"{column}\" IS NOT NULL AND (typeof(\"{column}\") <> 'blob' OR length(\"{column}\") <> 16);";
				Assert.That(await command.ExecuteScalarAsync(), Is.EqualTo(0L), $"{table.Name}.{column}");
			}
		}
		IAppUnitOfWork unit = scope.ServiceProvider.GetRequiredService<IAppUnitOfWork>();
		Account? account = await unit.AccountRepo.GetById(Guid.Parse("00000000-0000-0000-0000-000000000012"));
		Assert.That(account!.CategoryId, Is.EqualTo(Guid.Parse("00000000-0000-0000-0000-000000000020")));
		Account? cash = await unit.AccountRepo.GetById(Guid.Parse("00000000-0000-0000-0000-000000000011"));
		Assert.That(cash!.CategoryId, Is.Null);
	}

	[Test]
	public async Task Currency_RoundTripsCatalogMetadataAndNameOnlyUpdate()
	{
		Guid id;
		string englishName;
		string symbol;
		using (IServiceScope scope = _provider.CreateScope())
		{
			ICurrencyService service = scope.ServiceProvider.GetRequiredService<ICurrencyService>();
			ICurrencyCatalogService catalog = scope.ServiceProvider.GetRequiredService<ICurrencyCatalogService>();
			CurrencyProfile profile = (await catalog.GetAll()).Single(item => item.Code == "EUR");
			englishName = profile.EnglishName;
			symbol = profile.Symbol;
			id = await service.Add(EuroId, 40m);
		}
		using (IServiceScope scope = _provider.CreateScope())
		{
			ICurrencyService service = scope.ServiceProvider.GetRequiredService<ICurrencyService>();
			CurrencyInfo currency = await service.GetById(id);
			Assert.That((currency.Code, currency.Name, currency.EnglishName, currency.Symbol), Is.EqualTo(("EUR", "EUR", englishName, symbol)));
			await service.Update(id, new Business.Contracts.Services.Currencies.CurrencyParam { Name = "Euro" });
		}
		using (IServiceScope scope = _provider.CreateScope())
		{
			ICurrencyService service = scope.ServiceProvider.GetRequiredService<ICurrencyService>();
			CurrencyInfo currency = await service.GetById(id);
			Assert.That((currency.Code, currency.Name, currency.EnglishName, currency.Symbol), Is.EqualTo(("EUR", "Euro", englishName, symbol)));
			List<CurrencyRateInfo> rates = await scope.ServiceProvider.GetRequiredService<ICurrencyRateService>().GetRates(id);
			Assert.That(rates.Single().Rate, Is.EqualTo(40m));
		}
	}

	[Test]
	public async Task Currency_AddDeleteAdd_RestoresSameCurrencyAndInitialRate()
	{
		Guid deletedId;
		Guid newId;
		using (IServiceScope scope = _provider.CreateScope())
		{
			deletedId = await scope.ServiceProvider.GetRequiredService<ICurrencyService>().Add(EuroId, 40m);
		}
		using (IServiceScope scope = _provider.CreateScope())
		{
			await scope.ServiceProvider.GetRequiredService<ICurrencyService>().Delete(deletedId);
		}
		using (IServiceScope scope = _provider.CreateScope())
		{
			newId = await scope.ServiceProvider.GetRequiredService<ICurrencyService>().Add(EuroId, 54.2654m);
		}
		using (IServiceScope scope = _provider.CreateScope())
		{
			ICurrencyService service = scope.ServiceProvider.GetRequiredService<ICurrencyService>();
			Assert.That(newId, Is.EqualTo(deletedId));
			Assert.That((await service.GetAllCurrencies()).Single(currency => currency.Code == "EUR").Id, Is.EqualTo(newId));
			IAppUnitOfWork unit = scope.ServiceProvider.GetRequiredService<IAppUnitOfWork>();
			Assert.That((await unit.CurrencyRepo.GetById(deletedId))!.DeleteRevision, Is.Null);
			Assert.That((await unit.CurrencyRepo.GetAll()).Count(currency => currency.Code == "EUR"), Is.EqualTo(1));
			Assert.That((await unit.CurrencyRateRepo.GetAll()).Count(rate => rate.CurrencyId == deletedId), Is.EqualTo(1));
			List<CurrencyRateInfo> rates = await scope.ServiceProvider.GetRequiredService<ICurrencyRateService>().GetRates(newId);
			Assert.That(rates.Single().Rate, Is.EqualTo(40m));
			Assert.That(rates.Single().IsInitial, Is.True);
			Assert.ThrowsAsync<Business.Models.Exceptions.InvalidCurrencyException>(async () => await service.Add(EuroId, 1m));
		}
	}

	[Test]
	public async Task Currency_SeedIdentitiesMatchBundledCatalog()
	{
		using IServiceScope scope = _provider.CreateScope();
		IAppUnitOfWork unit = scope.ServiceProvider.GetRequiredService<IAppUnitOfWork>();
		using JsonDocument catalog = JsonDocument.Parse(await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "Assets", "currencies.json")));
		Dictionary<string, Guid> ids = catalog.RootElement.EnumerateArray().ToDictionary(
			profile => profile.GetProperty("code").GetString()!, profile => profile.GetProperty("id").GetGuid());
		foreach (Currency currency in await unit.CurrencyRepo.GetAll())
		{
			Assert.That(currency.Id, Is.EqualTo(ids[currency.Code]), currency.Code);
		}
	}

	[Test]
	public async Task Currency_HardDeleteAndAdd_ReusesPermanentIdentity()
	{
		Guid originalId;
		using (IServiceScope scope = _provider.CreateScope())
		{
			originalId = await scope.ServiceProvider.GetRequiredService<ICurrencyService>().Add(EuroId, 40m);
		}
		using (IServiceScope scope = _provider.CreateScope())
		{
			await scope.ServiceProvider.GetRequiredService<ICurrencyService>().Delete(originalId);
		}
		using (IServiceScope scope = _provider.CreateScope())
		{
			IAppUnitOfWork unit = scope.ServiceProvider.GetRequiredService<IAppUnitOfWork>();
			await unit.CurrencyRepo.HardDelete();
			Assert.That(await unit.CurrencyRepo.GetById(originalId), Is.Null);
		}
		using (IServiceScope scope = _provider.CreateScope())
		{
			Guid recreated = await scope.ServiceProvider.GetRequiredService<ICurrencyService>().Add(EuroId, 50m);
			Assert.That(recreated, Is.EqualTo(originalId));
		}
		using (IServiceScope scope = _provider.CreateScope())
		{
			IAppUnitOfWork unit = scope.ServiceProvider.GetRequiredService<IAppUnitOfWork>();
			Currency currency = (await unit.CurrencyRepo.GetById(originalId))!;
			Assert.That((currency.EditRevision, currency.DeleteRevision, currency.ModificationType),
				Is.EqualTo(((long?)null, (long?)null, ModificationType.None)));
			Assert.That((await unit.CurrencyRateRepo.GetByCurrencyId(originalId)).Single().Rate, Is.EqualTo(50m));
		}
	}

	[Test]
	public async Task Reports_RoundTripHierarchyAndUpdateInSeparateScope()
	{
		Guid groupId = Guid.NewGuid();
		Guid childId = Guid.NewGuid();
		Guid reportId = Guid.NewGuid();
		const string instructions = "{\"uninterpreted\":true}";
		using (IServiceScope scope = _provider.CreateScope())
		{
			IAppUnitOfWork unit = scope.ServiceProvider.GetRequiredService<IAppUnitOfWork>();
			unit.ReportGroupRepo.Add(new ReportGroup { Id = groupId, ParentId = RootsIds.ReportGroupId, Name = "Monthly", IsFavorite = true, Order = 3 });
			unit.ReportGroupRepo.Add(new ReportGroup { Id = childId, ParentId = groupId, Name = "Child" });
			unit.ReportRepo.Add(new Report { Id = reportId, GroupId = groupId, Name = "Spending", Json = instructions, IsFavorite = true, Order = 2, EditRevision = 7 });
			await unit.SaveChanges();
		}
		using (IServiceScope scope = _provider.CreateScope())
		{
			IAppUnitOfWork unit = scope.ServiceProvider.GetRequiredService<IAppUnitOfWork>();
			ReportGroup group = (await unit.ReportGroupRepo.GetWithContentsById(groupId))!;
			Assert.That(group.Children.Single().Id, Is.EqualTo(childId));
			Assert.That(group.Children.Single().Parent, Is.SameAs(group));
			Report report = group.Elements.Single();
			Assert.That(report.Group, Is.SameAs(group));
			Assert.That((report.Id, report.Json, report.IsFavorite, report.Order, report.EditRevision), Is.EqualTo((reportId, instructions, true, 2, 7L)));
			Assert.That((group.ParentId, group.IsFavorite, group.Order), Is.EqualTo((RootsIds.ReportGroupId, true, 3)));
			report.GroupId = RootsIds.ReportGroupId;
			report.Name = "Renamed";
			report.IsFavorite = false;
			report.Order = 4;
			report.ModificationType = ModificationType.Content | ModificationType.Order;
			unit.ReportRepo.Update(report);
			await unit.SaveChanges();
		}
		using (IServiceScope scope = _provider.CreateScope())
		{
			IAppUnitOfWork unit = scope.ServiceProvider.GetRequiredService<IAppUnitOfWork>();
			Report report = (await unit.ReportRepo.GetById(reportId))!;
			Assert.That((report.GroupId, report.Name, report.Json, report.IsFavorite, report.Order), Is.EqualTo((RootsIds.ReportGroupId, "Renamed", instructions, false, 4)));
			Assert.That((await unit.ReportGroupRepo.GetWithContentsById(groupId))!.Elements, Is.Empty);
		}
	}

	[Test]
	public async Task LocalNamingSettings_RoundTripAndDriveBusinessNameGeneration()
	{
		using (IServiceScope scope = _provider.CreateScope())
		{
			IAppUnitOfWork unit = scope.ServiceProvider.GetRequiredService<IAppUnitOfWork>();
			LocalConfig config = (await unit.LocalConfigRepo.GetAll()).Single();
			Assert.That(config.AccountNameAddCurrency, Is.False);
			Assert.That(config.AccountNameSeparator, Is.EqualTo("/"));
			config.DisplayName = "Household";
			config.LastLocalEdit = DateTime.UnixEpoch.AddTicks(7654321);
			config.AccountNameSeparator = "|";
			config.AccountNameOrder = AccountNameOrder.ProjectCategoryCorrespondent;
			config.AccountNameAddCurrency = true;
			unit.LocalConfigRepo.Update(config);
			await unit.SaveChanges();
		}
		using (IServiceScope scope = _provider.CreateScope())
		{
			IAppUnitOfWork unit = scope.ServiceProvider.GetRequiredService<IAppUnitOfWork>();
			LocalConfig config = (await unit.LocalConfigRepo.GetAll()).Single();
			Assert.That(config.DisplayName, Is.EqualTo("Household"));
			Assert.That(config.LastLocalEdit, Is.EqualTo(DateTime.UnixEpoch.AddTicks(7654321)));
			Assert.That(config.LastLocalEdit.Kind, Is.EqualTo(DateTimeKind.Utc));
			Assert.That((config.AccountNameSeparator, config.AccountNameOrder, config.AccountNameAddCurrency), Is.EqualTo(("|", AccountNameOrder.ProjectCategoryCorrespondent, true)));
			Guid baseCurrencyId = (await unit.SystemConfigRepo.GetAll()).Single().BaseCurrencyId;
			IAccountService accounts = scope.ServiceProvider.GetRequiredService<IAccountService>();
			Assert.That(await accounts.GetDefaultName(null, null, null, baseCurrencyId), Is.EqualTo("||(UAH)"));
		}
	}

	[TestCase(null, null, ModificationType.None, true)]
	[TestCase(null, 0L, ModificationType.None, true)]
	[TestCase(5L, 0L, ModificationType.None, true)]
	[TestCase(null, 0L, ModificationType.Content, true)]
	[TestCase(0L, null, ModificationType.None, false)]
	[TestCase(5L, null, ModificationType.None, false)]
	[TestCase(5L, null, ModificationType.Content, true)]
	[TestCase(5L, null, ModificationType.Order, true)]
	[TestCase(5L, null, ModificationType.Content | ModificationType.Order, true)]
	[TestCase(0L, 0L, ModificationType.Content, true)]
	[TestCase(5L, 0L, ModificationType.Content, true)]
	[TestCase(5L, 0L, ModificationType.None, true)]
	[TestCase(5L, 5L, ModificationType.None, false)]
	public async Task GetChanges_SelectsUncapturedRowsIncludingDeletions(long? editRevision, long? deleteRevision, ModificationType flags, bool expected)
	{
		using IServiceScope scope = _provider.CreateScope();
		IAppUnitOfWork unit = scope.ServiceProvider.GetRequiredService<IAppUnitOfWork>();
		Currency currency = new()
		{
			Id = Guid.NewGuid(), Code = "TST", Symbol = "T", EnglishName = "Test", Name = "Test",
			EditRevision = editRevision, DeleteRevision = deleteRevision, ModificationType = flags
		};
		unit.CurrencyRepo.Add(currency);
		await unit.SaveChanges();
		AppDbContext context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
		context.ChangeTracker.Clear();
		ICollection<Currency> changes = await unit.CurrencyRepo.GetChanges();
		Assert.That(changes.Any(item => item.Id == currency.Id), Is.EqualTo(expected));
		Assert.That(context.ChangeTracker.Entries(), Is.Empty);
		Currency persisted = (await unit.CurrencyRepo.GetById(currency.Id))!;
		Assert.Multiple(() =>
		{
			Assert.That(persisted.EditRevision, Is.EqualTo(editRevision));
			Assert.That(persisted.DeleteRevision, Is.EqualTo(deleteRevision));
			Assert.That(persisted.ModificationType, Is.EqualTo(flags));
		});
	}

	[Test]
	public async Task GetChanges_LoadsEntriesForSoftDeletedAggregates()
	{
		await using SqliteCommand command = _lifetime.CreateCommand();
		command.CommandText = "UPDATE \"Transaction\" SET EditRevision = 5, DeleteRevision = 0, ModificationType = 1; UPDATE \"Template\" SET EditRevision = 5, DeleteRevision = 0, ModificationType = 1;";
		await command.ExecuteNonQueryAsync();
		using IServiceScope scope = _provider.CreateScope();
		IAppUnitOfWork unit = scope.ServiceProvider.GetRequiredService<IAppUnitOfWork>();
		ICollection<Transaction> transactions = await unit.TransactionRepo.GetChanges();
		ICollection<Template> templates = await unit.TemplateRepo.GetChanges();
		Assert.Multiple(() =>
		{
			Assert.That(transactions, Has.Count.EqualTo(2));
			Assert.That(transactions.Sum(item => item.Entries.Count), Is.EqualTo(4));
			Assert.That(templates, Has.Count.EqualTo(1));
			Assert.That(templates.Single().Entries, Has.Count.EqualTo(2));
			Assert.That(transactions.All(item => item.DeleteRevision == 0), Is.True);
			Assert.That(templates.Single().DeleteRevision, Is.Zero);
		});
		foreach (Transaction transaction in transactions)
		{
			Assert.That(transaction.Entries.Select(entry => entry.Position), Is.Ordered);
		}
		Assert.That(templates.Single().Entries.Select(entry => entry.Position), Is.Ordered);
		Assert.That(scope.ServiceProvider.GetRequiredService<AppDbContext>().ChangeTracker.Entries(), Is.Empty);
	}

	[Test]
	public async Task AcceptChanges_BulkClearsFlagsAndPreservesKnownRevisions()
	{
		using IServiceScope scope = _provider.CreateScope();
		IAppUnitOfWork unit = scope.ServiceProvider.GetRequiredService<IAppUnitOfWork>();
		await unit.CurrencyRepo.AcceptChanges();
		Currency created = new() { Id = Guid.NewGuid(), Code = "TS1", Symbol = "T", EnglishName = "Test", Name = "New" };
		Currency edited = new() { Id = Guid.NewGuid(), Code = "TS2", Symbol = "T", EnglishName = "Test", Name = "Edited", EditRevision = 7, ModificationType = ModificationType.Content | ModificationType.Order };
		Currency captured = new() { Id = Guid.NewGuid(), Code = "TS3", Symbol = "T", EnglishName = "Test", Name = "Captured", EditRevision = 0 };
		unit.CurrencyRepo.Add(created);
		unit.CurrencyRepo.Add(edited);
		unit.CurrencyRepo.Add(captured);
		await unit.SaveChanges();
		AppDbContext context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
		context.ChangeTracker.Clear();
		int count = await unit.CurrencyRepo.AcceptChanges();
		Currency first = (await unit.CurrencyRepo.GetById(created.Id))!;
		Currency second = (await unit.CurrencyRepo.GetById(edited.Id))!;
		Assert.Multiple(() =>
		{
			Assert.That(count, Is.EqualTo(2));
			Assert.That(first.EditRevision, Is.Zero);
			Assert.That(second.EditRevision, Is.EqualTo(7));
			Assert.That(second.ModificationType, Is.EqualTo(ModificationType.None));
			Assert.That(second.Name, Is.EqualTo("Edited"));
			Assert.That(second.DeleteRevision, Is.Null);
			Assert.That(context.ChangeTracker.Entries(), Is.Empty);
		});
		Assert.That(await unit.CurrencyRepo.AcceptChanges(), Is.Zero);
	}

	[Test]
	public async Task DeleteSoftDeleted_RemovesOnlyLocalMarkersAndCascadesOwnedEntries()
	{
		await using SqliteCommand command = _lifetime.CreateCommand();
		command.CommandText = "UPDATE \"Transaction\" SET DeleteRevision = 0 WHERE Description = 'Opening cash'; UPDATE \"Transaction\" SET DeleteRevision = 8 WHERE Description = 'Groceries'; UPDATE \"Template\" SET DeleteRevision = 0;";
		await command.ExecuteNonQueryAsync();
		using IServiceScope scope = _provider.CreateScope();
		IAppUnitOfWork unit = scope.ServiceProvider.GetRequiredService<IAppUnitOfWork>();
		Assert.That(await unit.TransactionRepo.HardDelete(), Is.EqualTo(1));
		Assert.That(await unit.TemplateRepo.HardDelete(), Is.EqualTo(1));
		Assert.That((await unit.TransactionRepo.GetAll()).Single().DeleteRevision, Is.EqualTo(8));
		Assert.That(await unit.TemplateRepo.GetAll(), Is.Empty);
		Assert.That(await unit.TransactionEntryRepo.GetAll(), Has.Count.EqualTo(2));
		Assert.That(await unit.TemplateEntryRepo.GetAll(), Is.Empty);
		Assert.That(await unit.TransactionRepo.HardDelete(), Is.Zero);
		Assert.That(await unit.AccountRepo.HardDelete(), Is.Zero);
	}

	[Test]
	public async Task BulkAcceptance_RollsBackWithCallerTransaction()
	{
		await using SqliteCommand command = _lifetime.CreateCommand();
		command.CommandText = "UPDATE \"Template\" SET DeleteRevision = 0;";
		await command.ExecuteNonQueryAsync();
		using (IServiceScope scope = _provider.CreateScope())
		{
			IAppUnitOfWork unit = scope.ServiceProvider.GetRequiredService<IAppUnitOfWork>();
			DataAccess.Core.Entities.IUnitOfWorkTransaction transaction = await unit.BeginTransaction();
			await unit.TemplateRepo.HardDelete();
			await unit.CurrencyRepo.AcceptChanges();
			Assert.That(await unit.TemplateRepo.GetAll(), Is.Empty);
			Assert.That(await unit.CurrencyRepo.GetChanges(), Is.Empty);
			await unit.RollbackTransaction(transaction);
		}
		using IServiceScope verify = _provider.CreateScope();
		IAppUnitOfWork restored = verify.ServiceProvider.GetRequiredService<IAppUnitOfWork>();
		Assert.That(await restored.TemplateRepo.GetAll(), Has.Count.EqualTo(1));
		Assert.That(await restored.TemplateEntryRepo.GetAll(), Has.Count.EqualTo(2));
		Assert.That(await restored.CurrencyRepo.GetChanges(), Is.Not.Empty);
	}
	[TestCase(false)]
	[TestCase(true)]
	public async Task SystemConfig_RoundTripsOptionalCloudIdentity(bool linked)
	{
		string? ownerKey = linked ? "provider|account-42" : null;
		string? masterKey = linked ? "master-42" : null;
		using (IServiceScope scope = _provider.CreateScope())
		{
			IAppUnitOfWork unit = scope.ServiceProvider.GetRequiredService<IAppUnitOfWork>();
			SystemConfig config = (await unit.SystemConfigRepo.GetAll()).Single();
			config.OwnerKey = ownerKey;
			config.MasterDatasetKey = masterKey;
			unit.SystemConfigRepo.Update(config);
			await unit.SaveChanges();
		}
		using IServiceScope verify = _provider.CreateScope();
		IAppUnitOfWork read = verify.ServiceProvider.GetRequiredService<IAppUnitOfWork>();
		SystemConfig loaded = (await read.SystemConfigRepo.GetAll()).Single();
		Assert.That((loaded.OwnerKey, loaded.MasterDatasetKey), Is.EqualTo((ownerKey, masterKey)));
	}

	[Test]
	public async Task SynchronizationMetadata_RoundTripsAndLoadsRegistration()
	{
		LocalRegistration registration = new()
		{
			Id = Guid.NewGuid(), LocalDatasetKey = "device-a",
			Registered = new DateTime(2026, 10, 20, 12, 30, 0, DateTimeKind.Utc).AddTicks(1234567),
			SyncDateTime = new DateTime(2026, 10, 21, 12, 30, 0, DateTimeKind.Utc), SyncRevision = 8
		};
		LocalSyncBatch batch = new()
		{
			Id = Guid.NewGuid(), LocalRegistrationId = registration.Id, LocalRegistration = registration,
			SyncKey = "batch-a", Revision = 9, PayloadHash = "payload-hash"
		};
		using (IServiceScope scope = _provider.CreateScope())
		{
			IAppUnitOfWork unit = scope.ServiceProvider.GetRequiredService<IAppUnitOfWork>();
			unit.LocalRegistrationRepo.Add(registration);
			unit.LocalSyncBatchRepo.Add(batch);
			SystemConfig config = (await unit.SystemConfigRepo.GetAll()).Single();
			config.CurrentRevision = long.MaxValue;
			unit.SystemConfigRepo.Update(config);
			await unit.SaveChanges();
		}
		using IServiceScope verify = _provider.CreateScope();
		IAppUnitOfWork read = verify.ServiceProvider.GetRequiredService<IAppUnitOfWork>();
		LocalSyncBatch loaded = (await read.LocalSyncBatchRepo.GetById(batch.Id))!;
		Assert.That((loaded.LocalRegistrationId, loaded.SyncKey, loaded.Revision, loaded.PayloadHash),
			Is.EqualTo((registration.Id, "batch-a", 9L, "payload-hash")));
		Assert.That(loaded.LocalRegistration.Id, Is.EqualTo(registration.Id));
		Assert.That(loaded.LocalRegistration.Registered, Is.EqualTo(registration.Registered));
		Assert.That(loaded.LocalRegistration.Registered.Kind, Is.EqualTo(DateTimeKind.Utc));
		Assert.That(loaded.LocalRegistration.SyncDateTime, Is.EqualTo(registration.SyncDateTime));
		Assert.That(loaded.LocalRegistration.SyncDateTime!.Value.Kind, Is.EqualTo(DateTimeKind.Utc));
		Assert.That(loaded.LocalRegistration.SyncRevision, Is.EqualTo(8));
		Assert.That((await read.SystemConfigRepo.GetAll()).Single().CurrentRevision, Is.EqualTo(long.MaxValue));
		await using SqliteCommand delete = _lifetime.CreateCommand();
		delete.CommandText = "DELETE FROM LocalRegistration WHERE LocalDatasetKey = 'device-a'";
		Assert.That(await delete.ExecuteNonQueryAsync(), Is.EqualTo(1));
		Assert.That(await read.LocalSyncBatchRepo.GetById(batch.Id), Is.Null);
	}

	[TestCase("registration")]
	[TestCase("batch")]
	[TestCase("foreignKey")]
	public async Task SynchronizationMetadata_RejectsDuplicateKeysAndMissingRegistration(string constraint)
	{
		Guid registrationId = Guid.NewGuid();
		using (IServiceScope scope = _provider.CreateScope())
		{
			IAppUnitOfWork unit = scope.ServiceProvider.GetRequiredService<IAppUnitOfWork>();
			unit.LocalRegistrationRepo.Add(new LocalRegistration { Id = registrationId, LocalDatasetKey = "device-a" });
			unit.LocalSyncBatchRepo.Add(new LocalSyncBatch { Id = Guid.NewGuid(), LocalRegistrationId = registrationId, SyncKey = "batch-a", PayloadHash = "hash" });
			await unit.SaveChanges();
		}
		using IServiceScope duplicate = _provider.CreateScope();
		IAppUnitOfWork invalid = duplicate.ServiceProvider.GetRequiredService<IAppUnitOfWork>();
		if (constraint == "registration")
		{
			invalid.LocalRegistrationRepo.Add(new LocalRegistration { Id = Guid.NewGuid(), LocalDatasetKey = "device-a" });
		}
		else
		{
			invalid.LocalSyncBatchRepo.Add(new LocalSyncBatch
			{
				Id = Guid.NewGuid(), LocalRegistrationId = constraint == "foreignKey" ? Guid.NewGuid() : registrationId,
				SyncKey = "batch-a", PayloadHash = "different-hash"
			});
		}
		Assert.ThrowsAsync<DbUpdateException>(async () => await invalid.SaveChanges());
	}

	[TestCase(false)]
	[TestCase(true)]
	public async Task BatchTransaction_CommitsOrRollsBackBusinessRevisionAndReceiptTogether(bool commit)
	{
		Guid registrationId = Guid.NewGuid();
		using (IServiceScope setup = _provider.CreateScope())
		{
			IAppUnitOfWork unit = setup.ServiceProvider.GetRequiredService<IAppUnitOfWork>();
			unit.LocalRegistrationRepo.Add(new LocalRegistration { Id = registrationId, LocalDatasetKey = "device-a" });
			await unit.SaveChanges();
		}
		string originalName;
		using (IServiceScope scope = _provider.CreateScope())
		{
			IAppUnitOfWork unit = scope.ServiceProvider.GetRequiredService<IAppUnitOfWork>();
			await using DataAccess.Core.Entities.IUnitOfWorkTransaction transaction = await unit.BeginTransaction();
			Currency currency = (await unit.CurrencyRepo.GetById((await unit.SystemConfigRepo.GetAll()).Single().BaseCurrencyId))!;
			originalName = currency.Name;
			currency.Name = "Batch changed name";
			unit.CurrencyRepo.Update(currency);
			SystemConfig config = (await unit.SystemConfigRepo.GetAll()).Single();
			config.CurrentRevision = 1;
			unit.SystemConfigRepo.Update(config);
			unit.LocalSyncBatchRepo.Add(new LocalSyncBatch
			{
				Id = Guid.NewGuid(), LocalRegistrationId = registrationId, SyncKey = "batch-a", Revision = 1, PayloadHash = "hash"
			});
			await unit.SaveChanges();
			if (commit) { await unit.CommitTransaction(transaction); }
			else { await unit.RollbackTransaction(transaction); }
		}
		using IServiceScope verify = _provider.CreateScope();
		IAppUnitOfWork read = verify.ServiceProvider.GetRequiredService<IAppUnitOfWork>();
		Assert.That((await read.CurrencyRepo.GetById((await read.SystemConfigRepo.GetAll()).Single().BaseCurrencyId))!.Name, Is.EqualTo(commit ? "Batch changed name" : originalName));
		Assert.That((await read.SystemConfigRepo.GetAll()).Single().CurrentRevision, Is.EqualTo(commit ? 1L : 0L));
		Assert.That(await read.LocalSyncBatchRepo.GetAll(), Has.Count.EqualTo(commit ? 1 : 0));
	}
}
