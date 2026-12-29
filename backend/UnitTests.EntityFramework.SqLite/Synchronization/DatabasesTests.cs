using Master.Impl.Operations.MasterRegistry;
using NSubstitute.Extensions;
using Administration.DataAccess.Contracts;
using Administration.DataAccess.EntityFramework;
using Business.Contracts.Services;
using Business.Contracts.Services.Currencies;
using Business.Impl;
using Business.Models.Constants;
using Business.Models.Entities;
using Business.Models.Enums;
using DataAccess.Contracts;
using DataAccess.Contracts.Commands;
using DataAccess.Core.EntityFramework.Contracts;
using DataAccess.EntityFramework.SqLite;
using Exchange.Models.Databases;
using Master.Contracts.Services;
using Master.Contracts.Services.Security;
using Master.Impl;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using NUnit.Framework;
using Shared.Contracts;
using Shared.Impl;
using Synchronization.Contracts.Adapters.Databases;
using Synchronization.Contracts.Adapters.Master;
using Synchronization.Contracts.Services.Databases;
using Synchronization.Contracts.Services.Synchronizations;
using Synchronization.Impl;
using Synchronization.Impl.Adapters;
using ISync = Synchronization.Contracts.Services.ISynchronizationService;

namespace UnitTests.EntityFramework.SqLite.Synchronization;

/// <summary>Exercises the real registry, SQLite files and domain services without a cloud host.</summary>
[TestFixture(Category = "Local")]
public sealed class DatabasesTests
{
	private DirectoryInfo _root = null!;
	private string _owner = null!;
	private DateTime _now;
	private ServiceProvider _server = null!;
	private IMasterAdapter _remote = null!;
	private string Server => Path.Combine(_root.FullName, "server");

	private ServiceCollection Modules(string client)
	{
		IConfiguration config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
		{
			[StorageValues.LocalDirectoryConfigurationKey] = Path.Combine(_root.FullName, client, "Databases"),
			["fileStorage:Root"] = Server
		}).Build();
		ServiceCollection services = new();
		services.AddSingleton(config);
		services.AddSharedModule();
		IDateTimeService clock = Substitute.For<IDateTimeService>();
		clock.UtcNow.Returns(_ => _now);
		services.AddSingleton(clock);
		services.AddEntityFrameworkSqLiteModule();
		return services;
	}

	private ServiceProvider Client(string name)
	{
		ServiceCollection services = Modules(name);
		services.AddSingleton(_remote);
		services.AddCurrencyCatalog();
		services.AddDatabaseSynchronization();
		return services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
	}

	[SetUp]
	public async Task Initialize()
	{
		_root = Directory.CreateTempSubdirectory("databases-");
		Directory.CreateDirectory(Server);
		_now = DateTime.UtcNow;
		_owner = Guid.NewGuid().ToString();
		ServiceCollection services = Modules("host");
		IMasterOwnerContext caller = Substitute.For<IMasterOwnerContext>();
		caller.GetOwnerKey().Returns(_ => _owner);
		services.AddSingleton(caller);
		services.AddMasterModule();
		services.AddMasterAdministration();
		services.AddAdministrationEntityFrameworkModule(options =>
			options.UseSqlite($"Data Source={Path.Combine(_root.FullName, "registry.db")};Pooling=False"));
		_server = services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
		await using AsyncServiceScope scope = _server.CreateAsyncScope();
		IAdministrationUnitOfWork unit = scope.ServiceProvider.GetRequiredService<IAdministrationUnitOfWork>();
		await ((IEntityFrameworkUnitOfWork)unit).Database.EnsureCreatedAsync();
		ObsoleteLocalMasterAdapter sync = new ObsoleteLocalMasterAdapter(_server.GetRequiredService<IServiceScopeFactory>());
		_remote = Substitute.For<IMasterAdapter>();
		_remote.ListMasters(_owner, Arg.Any<CancellationToken>()).Returns(_ => Admin(service => service.ListMasters()));
		_remote.CreateMaster(_owner, Arg.Any<CreateMasterParam>(), Arg.Any<CancellationToken>())
			.Returns(call => Admin(service => service.CreateMaster(call.Arg<CreateMasterParam>())));
		_remote.RegisterLocal(_owner, Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
			.Returns(call => Admin(service => service.RegisterLocal((string)call[1], (string)call[2])));
		_remote.UnregisterLocal(_owner, Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
			.Returns(call => Admin(async service =>
			{
				await service.UnregisterLocal((string)call[1], (string)call[2]);
				return true;
			}));
		_remote.DeleteMaster(_owner, Arg.Any<string>(), Arg.Any<CancellationToken>())
			.Returns(call => Admin(async service =>
			{
				await service.DeleteMaster((string)call[1]);
				return true;
			}));
		_remote.CheckAuthorization(_owner, Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
			.Returns(AuthorizationResult.Authorized);
		_remote.Download(_owner, Arg.Any<DownloadRequest>(), Arg.Any<CancellationToken>())
			.Returns(call => sync.Download(call.Arg<DownloadRequest>()));
		_remote.Synchronize(_owner, Arg.Any<SynchronizeRequest>(), Arg.Any<CancellationToken>())
			.Returns(call => sync.Synchronize(call.Arg<SynchronizeRequest>()));
		_remote.Acknowledge(_owner, Arg.Any<AcknowledgeRequest>(), Arg.Any<CancellationToken>())
			.Returns(call => sync.Acknowledge(call.Arg<AcknowledgeRequest>()));
	}

	private async Task<T> Admin<T>(Func<IMasterAdministrationService, Task<T>> run)
	{
		await using AsyncServiceScope scope = _server.CreateAsyncScope();
		return await run(scope.ServiceProvider.GetRequiredService<IMasterAdministrationService>());
	}

	[TearDown]
	public async Task Cleanup()
	{
		await _server.DisposeAsync();
		_root.Delete(true);
	}

	private static async Task<string> Create(IServiceProvider services, string name)
	{
		IReadOnlyList<CurrencyProfile> currencies = await services.GetRequiredService<ICurrencyCatalogService>().GetAll();
		return await services.GetRequiredService<ILocalSetupService>().CreateLocal(new CreateLocalParam
		{
			DisplayName = name, BaseCurrencyId = currencies.Single(c => c.Code == "EUR").Id
		});
	}

	[Test]
	public async Task SelectionSurvivesRestartAndFailedSwitch()
	{
		await using ServiceProvider client = Client("A");
		await using AsyncServiceScope scope = client.CreateAsyncScope();
		ILocalSetupService setup = scope.ServiceProvider.GetRequiredService<ILocalSetupService>();
		Assert.That(await setup.GetCurrentLocal(), Is.Null);
		string first = await Create(scope.ServiceProvider, "First");
		string second = await Create(scope.ServiceProvider, "Second");
		Assert.ThrowsAsync<InvalidOperationException>(async () => await Create(scope.ServiceProvider, " first "));
		await setup.OpenLocal(first);
		IUnitOfWorkFactory factory = scope.ServiceProvider.GetRequiredService<IUnitOfWorkFactory>();
		Assert.That(factory.CreateLocal(), Is.SameAs(factory.CreateLocal(first)));
		await setup.OpenLocal(second);
		Assert.ThrowsAsync<InvalidDataException>(() => setup.OpenLocal(Guid.NewGuid().ToString()));
		Assert.That(factory.CreateLocal(), Is.SameAs(factory.CreateLocal(first)));
		await using AsyncServiceScope other = client.CreateAsyncScope();
		IUnitOfWorkFactory next = other.ServiceProvider.GetRequiredService<IUnitOfWorkFactory>();
		Assert.That((await next.CreateLocal().LocalConfigRepo.GetAll()).Single().DisplayName, Is.EqualTo("Second"));
		Assert.That(await setup.GetLocals(), Has.Count.EqualTo(2));
	}

	[Test]
	public async Task PublicationAttachSyncDisconnectAndDelete()
	{
		await using ServiceProvider first = Client("A");
		await using ServiceProvider second = Client("B");
		await using AsyncServiceScope a = first.CreateAsyncScope();
		await using AsyncServiceScope b = second.CreateAsyncScope();
		ILocalSetupService setup = a.ServiceProvider.GetRequiredService<ILocalSetupService>();
		ILocalSetupService other = b.ServiceProvider.GetRequiredService<ILocalSetupService>();
		string key = await Create(a.ServiceProvider, "Origin");
		await setup.OpenLocal(key);
		await setup.CreateMaster(key, _owner);
		MasterInfo publication = (await setup.GetMasters(_owner)).Single();
		Assert.That(publication.MatchingLocal?.LocalDatasetKey, Is.EqualTo(key));
		Assert.That(publication.Master.State, Is.EqualTo(MasterPublicState.Active));
		string master = publication.Master.MasterDatasetKey;
		string copy = await other.ConnectLocal(_owner, master, "Copy");
		Assert.That(await other.ConnectLocal(_owner, master, "Duplicate"), Is.EqualTo(copy));
		await other.OpenLocal(copy);
		ILocalUnitOfWork source = a.ServiceProvider.GetRequiredService<IUnitOfWorkFactory>().CreateLocal();
		Currency currency = (await source.CurrencyRepo.GetAll()).Single();
		currency.Name = "Euro";
		currency.ModificationType = ModificationType.Content;
		source.CurrencyRepo.Update(currency);
		await source.SaveChanges();
		SynchronizeInfo result = await a.ServiceProvider.GetRequiredService<ISync>().Synchronize();
		Assert.That(result.Revision, Is.EqualTo(1));
		string directory = Path.Combine(Server, "Master_" + master);
		string obsolete = Path.Combine(directory, "snapshot_0.db");
		File.Copy(Path.Combine(directory, "master.db"), obsolete);
		_now = _now.AddDays(90);
		ISync sync = b.ServiceProvider.GetRequiredService<ISync>();
		Assert.That((await sync.Synchronize()).Outcome, Is.EqualTo(SynchronizationOutcome.Complete));
		Assert.That(File.Exists(obsolete), Is.False);
		Assert.That(File.Exists(Path.Combine(directory, "snapshot_1.db")), Is.True);
		ILocalUnitOfWork destination = b.ServiceProvider.GetRequiredService<IUnitOfWorkFactory>().CreateLocal();
		Assert.That((await destination.CurrencyRepo.GetAll()).Single().Name, Is.EqualTo("Euro"));
		_now = _now.AddDays(1);
		MasterOperationException? error = Assert.ThrowsAsync<MasterOperationException>(async () => await a.ServiceProvider.GetRequiredService<ISync>().Synchronize());
		Assert.That(error!.Failure, Is.EqualTo(MasterFailure.RegistrationRemoved));
		Assert.That((await setup.GetCurrentLocal())!.OwnerKey, Is.Null);
		TaskCompletionSource pendingNotice = new(TaskCreationOptions.RunContinuationsAsynchronously);
		_remote.Configure().UnregisterLocal(_owner, master, copy, Arg.Any<CancellationToken>()).Returns(pendingNotice.Task);
		await other.DisconnectLocal(copy).WaitAsync(TimeSpan.FromSeconds(5));
		await other.DisconnectLocal(copy);
		pendingNotice.SetResult();
		await _remote.Received(1).UnregisterLocal(_owner, master, copy, Arg.Any<CancellationToken>());
		Assert.That((await other.GetCurrentLocal())!.OwnerKey, Is.Null);
		await setup.DeleteMaster(_owner, master);
		await setup.DeleteMaster(_owner, master);
		Assert.That(await setup.GetMasters(_owner), Is.Empty);
	}

	[Test]
	public async Task RepeatedCreateReusesEqualEditAndReplacesOnlyOlderPublication()
	{
		await using ServiceProvider client = Client("A");
		await using AsyncServiceScope scope = client.CreateAsyncScope();
		IServiceProvider services = scope.ServiceProvider;
		IUnitOfWorkFactory factory = services.GetRequiredService<IUnitOfWorkFactory>();
		ICreateBackupCommand backup = services.GetRequiredService<ICreateBackupCommand>();
		string key = await Create(services, "Origin");
		ILocalUnitOfWork unit = factory.CreateLocal(key);
		await using Stream snapshot = await backup.CreateBackup(unit, default);
		Task<string> Publish(Stream source)
		{
			source.Position = 0;
			return Admin(service => service.CreateMaster(new CreateMasterParam { LocalDatasetKey = key, Snapshot = source }));
		}
		string first = await Publish(snapshot);
		Assert.That(await Publish(snapshot), Is.EqualTo(first));
		MasterOperationException? denied = Assert.ThrowsAsync<MasterOperationException>(async () =>
			await Admin(service => service.RegisterLocal(first, Guid.NewGuid().ToString())));
		Assert.That(denied!.Failure, Is.EqualTo(MasterFailure.MasterNotActive));
		Currency currency = (await unit.CurrencyRepo.GetAll()).Single();
		currency.Name = "Edited";
		currency.ModificationType = ModificationType.Content;
		unit.CurrencyRepo.Update(currency);
		await unit.SaveChanges();
		Assert.That(await unit.CurrencyRepo.GetChanges(), Is.Empty);
		Assert.That(await unit.LocalJsonRepo.GetAll(), Is.Empty);
		await using Stream updated = await backup.CreateBackup(unit, default);
		string second = await Publish(updated);
		Assert.That(second, Is.Not.EqualTo(first));
		Assert.That(File.Exists(Path.Combine(Server, "Master_" + first, "master.db")), Is.False);
		MasterOperationException? stale = Assert.ThrowsAsync<MasterOperationException>(async () => await Publish(snapshot));
		Assert.That(stale!.Failure, Is.EqualTo(MasterFailure.StaleCreation));
		string owner = _owner;
		_owner = Guid.NewGuid().ToString();
		Assert.That(await Admin(service => service.ListMasters()), Is.Empty);
		_owner = owner;
		_now = _now.AddDays(2);
		Assert.That((await Admin(service => service.ListMasters())).Single().MasterDatasetKey, Is.EqualTo(second));
		_now = _now.AddDays(1);
		Assert.That(await Admin(service => service.ListMasters()), Is.Empty);
	}

	[Test]
	public async Task LostAcknowledgementKeepsLinkAndNextSyncActivates()
	{
		await using ServiceProvider client = Client("A");
		await using AsyncServiceScope scope = client.CreateAsyncScope();
		ILocalSetupService setup = scope.ServiceProvider.GetRequiredService<ILocalSetupService>();
		string key = await Create(scope.ServiceProvider, "First");
		await setup.OpenLocal(key);
		int attempts = 0;
		ObsoleteLocalMasterAdapter sync = new ObsoleteLocalMasterAdapter(_server.GetRequiredService<IServiceScopeFactory>());
		_remote.Configure().Acknowledge(_owner, Arg.Any<AcknowledgeRequest>(), Arg.Any<CancellationToken>())
			.Returns(call => ++attempts == 1 ? Task.FromException<AcknowledgeResponse>(new IOException()) :
				sync.Acknowledge(call.Arg<AcknowledgeRequest>()));
		await setup.CreateMaster(key, _owner);
		Assert.That((await setup.GetMasters(_owner)).Single().Master.State, Is.EqualTo(MasterPublicState.Created));
		SynchronizeInfo result = await scope.ServiceProvider.GetRequiredService<ISync>().Synchronize();
		Assert.That(result.Outcome, Is.EqualTo(SynchronizationOutcome.Complete));
		Assert.That((await setup.GetMasters(_owner)).Single().Master.State, Is.EqualTo(MasterPublicState.Active));
	}

	[Test]
	public async Task LocalEditedWhilePublishingIsNeverOverwritten()
	{
		await using ServiceProvider client = Client("A");
		await using AsyncServiceScope scope = client.CreateAsyncScope();
		ILocalSetupService setup = scope.ServiceProvider.GetRequiredService<ILocalSetupService>();
		string key = await Create(scope.ServiceProvider, "First");
		await setup.OpenLocal(key);
		_remote.Configure().CreateMaster(_owner, Arg.Any<CreateMasterParam>(), Arg.Any<CancellationToken>())
			.Returns(async call =>
			{
				string master = await Admin(service => service.CreateMaster(call.Arg<CreateMasterParam>()));
				await using AsyncServiceScope editScope = client.CreateAsyncScope();
				ILocalUnitOfWork unit = editScope.ServiceProvider.GetRequiredService<IUnitOfWorkFactory>().CreateLocal();
				Currency currency = (await unit.CurrencyRepo.GetAll()).Single();
				currency.Name = "During upload";
				unit.CurrencyRepo.Update(currency);
				await unit.SaveChanges();
				return master;
			});
		Assert.ThrowsAsync<InvalidOperationException>(() => setup.CreateMaster(key, _owner));
		Assert.That((await setup.GetCurrentLocal())!.OwnerKey, Is.Null);
		ILocalUnitOfWork local = scope.ServiceProvider.GetRequiredService<IUnitOfWorkFactory>().CreateLocal();
		Assert.That((await local.CurrencyRepo.GetAll()).Single().Name, Is.EqualTo("During upload"));
		Assert.That((await setup.GetMasters(_owner)).Single().Master.State, Is.EqualTo(MasterPublicState.Created));
	}

	[Test]
	public async Task InterruptedAttachUsesNewRegistrationAndServerDeletionDetachesOnSync()
	{
		await using ServiceProvider first = Client("A");
		await using ServiceProvider second = Client("B");
		await using AsyncServiceScope a = first.CreateAsyncScope();
		await using AsyncServiceScope b = second.CreateAsyncScope();
		ILocalSetupService setup = a.ServiceProvider.GetRequiredService<ILocalSetupService>();
		ILocalSetupService other = b.ServiceProvider.GetRequiredService<ILocalSetupService>();
		string key = await Create(a.ServiceProvider, "Origin");
		await setup.OpenLocal(key);
		await setup.CreateMaster(key, _owner);
		string master = (await setup.GetCurrentLocal())!.MasterDatasetKey!;
		ObsoleteLocalMasterAdapter sync = new ObsoleteLocalMasterAdapter(_server.GetRequiredService<IServiceScopeFactory>());
		List<string> keys = [];
		_remote.Configure().Download(_owner, Arg.Any<DownloadRequest>(), Arg.Any<CancellationToken>())
			.Returns(call =>
			{
				DownloadRequest request = call.Arg<DownloadRequest>();
				keys.Add(request.LocalDatasetKey);
				return keys.Count == 1 ? Task.FromException<DownloadResponse>(new IOException()) : sync.Download(request);
			});
		Assert.ThrowsAsync<IOException>(async () => await other.ConnectLocal(_owner, master, "Copy"));
		string copy = await other.ConnectLocal(_owner, master, "Copy");
		Assert.That(keys, Has.Count.EqualTo(2));
		Assert.That(keys[0], Is.Not.EqualTo(copy));
		Assert.That(keys[1], Is.EqualTo(copy));
		await other.OpenLocal(copy);
		await setup.DeleteMaster(_owner, master);
		MasterOperationException? failure = Assert.ThrowsAsync<MasterOperationException>(async () => await b.ServiceProvider.GetRequiredService<ISync>().Synchronize());
		Assert.That(failure!.Failure, Is.EqualTo(MasterFailure.MasterDeleted));
		Assert.That((await other.GetCurrentLocal())!.MasterDatasetKey, Is.Null);
	}

	[Test]
	public async Task CleanupHonorsAcknowledgementsAndPurgesAfterFinalExpiry()
	{
		await using ServiceProvider client = Client("A");
		await using AsyncServiceScope scope = client.CreateAsyncScope();
		ILocalSetupService setup = scope.ServiceProvider.GetRequiredService<ILocalSetupService>();
		string key = await Create(scope.ServiceProvider, "First");
		await setup.CreateMaster(key, _owner);
		string master = (await setup.GetMasters(_owner)).Single().Master.MasterDatasetKey;
		string directory = Path.Combine(Server, "Master_" + master);
		await using AsyncServiceScope server = _server.CreateAsyncScope();
		IMasterRegistryOperation registry = server.ServiceProvider.GetRequiredService<IMasterRegistryOperation>();
		IMasterUnitOfWork unit = server.ServiceProvider.GetRequiredService<IUnitOfWorkFactory>().CreateMaster(master, directory);
		DatabaseFacade database = ((IEntityFrameworkUnitOfWork)unit).Database;
		await database.ExecuteSqlRawAsync("""
			UPDATE SystemConfig SET CurrentRevision = 12;
			UPDATE LocalRegistration SET SyncDateTime = NULL;
			INSERT INTO Category (Id, EditRevision, DeleteRevision, ModificationType, Name, "Order", IsFavorite, GroupId)
			SELECT randomblob(16), 1, revision, 0, 'Deleted', 0, 0, Id
			FROM CategoryGroup CROSS JOIN (SELECT 8 AS revision UNION ALL SELECT 12);
			""");
		Task<int> Count() => database.SqlQueryRaw<int>("SELECT COUNT(*) AS Value FROM Category").SingleAsync();
		await registry.Cleanup(
			unit,
			key,
			default);
		Assert.That(await Count(), Is.EqualTo(2));
		await database.ExecuteSqlRawAsync("UPDATE LocalRegistration SET SyncDateTime = Registered, SyncRevision = 8");
		unit.LocalRegistrationRepo.Add(new Business.Models.Entities.Synchronizations.LocalRegistration
		{
			Id = Guid.NewGuid(), LocalDatasetKey = Guid.NewGuid().ToString(), Registered = _now
		});
		await unit.SaveChanges();
		await registry.Cleanup(
			unit,
			key,
			default);
		Assert.That(await Count(), Is.EqualTo(1));
		_now = _now.AddDays(91);
		Assert.That((await registry.Cleanup(
			unit,
			key,
			default)).Registered, Is.False);
		Assert.That(await Count(), Is.Zero);
		Assert.That(await unit.LocalRegistrationRepo.GetAll(), Is.Empty);
	}
}
