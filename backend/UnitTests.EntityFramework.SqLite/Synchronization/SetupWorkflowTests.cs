using Synchronization.Contracts.Services.Synchronizations;
using Shared.Contracts.Storage;
using Business.Contracts.Services;
using Business.Impl;
using Business.Models.Constants;
using Business.Models.Exceptions;
using DataAccess.EntityFramework.SqLite;
using Exchange.Models.Setups;
using Master.Contracts.Services;
using Master.Impl;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using Shared.Impl;
using Synchronization.Contracts.Services;
using Synchronization.Contracts.Services.Setups;
using Synchronization.Impl;

namespace UnitTests.EntityFramework.SqLite.Synchronization;

/// <summary>
/// Exercises the two Setup workflows through real folder storage and SQLite.
/// The test root is isolated from installed clients and configured servers.
/// Independent providers represent separate installation directories.
/// The packaged template and currency catalog are used without test seeds.
/// Assertions inspect only databases created under the fixture root.
/// Master registration, revision and acknowledgement are verified on disk.
/// Every test disposes its scopes before removing its own files.
/// </summary>
[TestFixture(Category = "Local")]
public sealed class SetupWorkflowTests
{
	private DirectoryInfo _root = null!;
	private string Server => Path.Combine(_root.FullName, "server");
	private string Local(string client) => Path.Combine(_root.FullName, client, "local.db");
	private string Master(string id) => Path.Combine(Server, $"Master_{id}", "master.db");

	[SetUp]
	public void Initialize()
	{
		_root = Directory.CreateTempSubdirectory("dehb-setup-");
		Directory.CreateDirectory(Server);
	}

	[TearDown]
	public void Cleanup() => _root.Delete(true);

	private ServiceProvider Client(string name)
	{
		IConfiguration configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
		{
			[StorageValues.LocalDirectoryConfigurationKey] = Path.GetDirectoryName(Local(name)),
			["fileStorage:Root"] = Server
		}).Build();
		ServiceCollection services = new();
		services.AddSingleton(configuration);
		services.AddSharedModule();
		services.AddCurrencyCatalog();
		services.AddEntityFrameworkSqLiteModule();
		services.AddMasterModule();
		services.AddMasterSetup();
		services.AddSynchronizationModule();
		services.AddLocalMasterAdapter();
		return services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
	}

	private static object? Sql(string file, string sql)
	{
		using SqliteConnection connection = new($"Data Source={file};Pooling=False;Mode=ReadWrite");
		connection.Open();
		using SqliteCommand command = connection.CreateCommand();
		command.CommandText = sql;
		return command.ExecuteScalar();
	}

	private static async Task<CreateLocalParam> Input(IServiceProvider services) => new()
	{
		BaseCurrencyId = (await services.GetRequiredService<ICurrencyCatalogService>().GetAll()).Single(c => c.Code == "EUR").Id,
		LocalDatasetKey = Guid.NewGuid().ToString("D"), AmountPrecision = 2, RatePrecision = 4
	};

	[Test]
	public async Task CreateAndConnect_InstallIndependentClientsAndAcknowledgeRevisionZero()
	{
		await using ServiceProvider first = Client("one");
		await using AsyncServiceScope scope = first.CreateAsyncScope();
		ILocalSetupService setup = scope.ServiceProvider.GetRequiredService<ILocalSetupService>();
		Assert.That(await setup.GetStartupState(), Is.EqualTo(StartupState.LocalMissing));
		Assert.That(await setup.GetMasters(), Is.Empty);
		CreateLocalParam input = await Input(scope.ServiceProvider);
		await setup.Create(input);
		string masterId = (await setup.GetMasters()).Single().Id;
		Assert.That(await setup.GetStartupState(), Is.EqualTo(StartupState.LocalAvailable));
		Assert.ThrowsAsync<InvalidOperationException>(() => setup.Create(input));
		Assert.That(Sql(Local("one"), "SELECT Code FROM Currency"), Is.EqualTo("EUR"));
		Assert.That(Sql(Local("one"), "SELECT Rate FROM CurrencyRate"), Is.EqualTo(10000));
		Assert.That(Sql(Local("one"), "SELECT Name FROM Account"), Is.EqualTo("Rebalancing"));
		Assert.That(Sql(Local("one"), "SELECT LocalDatasetKey FROM LocalConfig"), Is.EqualTo(input.LocalDatasetKey));
		await using ServiceProvider second = Client("two");
		await using AsyncServiceScope other = second.CreateAsyncScope();
		ILocalSetupService connect = other.ServiceProvider.GetRequiredService<ILocalSetupService>();
		string key = "device-2_local-1";
		await connect.Connect(masterId, key);
		Assert.That(Sql(Local("two"), "SELECT LocalDatasetKey FROM LocalConfig"), Is.EqualTo(key));
		Assert.That(Sql(Master(masterId), "SELECT COUNT(*) FROM LocalRegistration WHERE SyncRevision = 0 AND SyncDateTime IS NOT NULL"), Is.EqualTo(2));
		Assert.That(Sql(Master(masterId), "SELECT CurrentRevision FROM SystemConfig"), Is.EqualTo(0));
		Assert.That(Directory.GetFiles(Server, "snapshot*", SearchOption.AllDirectories), Is.Empty);
	}

	[Test]
	public async Task Retry_ValidatesIdentityAndRegistersWithoutChangingThePublishedSnapshot()
	{
		Directory.Delete(Server);
		await using ServiceProvider client = Client("client");
		await using AsyncServiceScope scope = client.CreateAsyncScope();
		IMasterSetupService master = scope.ServiceProvider.GetRequiredService<IMasterSetupService>();
		ILocalSetupService setup = scope.ServiceProvider.GetRequiredService<ILocalSetupService>();
		Assert.That(await setup.GetMasters(), Is.Empty);
		Assert.That(Directory.Exists(Server), Is.True);
		CreateLocalParam input = await Input(scope.ServiceProvider);
		CreateMasterParam create = new()
		{
			MasterId = Guid.NewGuid().ToString("D"), BaseCurrencyId = input.BaseCurrencyId, AmountPrecision = 2, RatePrecision = 4
		};
		await master.CreateMaster(create);
		await master.CreateMaster(create);
		Assert.ThrowsAsync<InvalidOperationException>(() => master.CreateMaster(create with { AmountPrecision = 3 }));
		string file = Master(create.MasterId);
		Sql(file, "UPDATE SystemConfig SET CurrentRevision=7");
		string snapshot = Path.Combine(Path.GetDirectoryName(file)!, StorageValues.SnapshotFileName(7));
		File.Copy(file, snapshot);
		byte[] original = await File.ReadAllBytesAsync(snapshot);
		Assert.That(await master.RegisterLocal(create.MasterId, input.LocalDatasetKey), Is.EqualTo(7));
		await setup.Connect(create.MasterId, input.LocalDatasetKey);
		Assert.That(Sql(file, "SELECT COUNT(*) FROM LocalRegistration"), Is.EqualTo(1));
		Assert.That(Sql(file, "SELECT SyncRevision FROM LocalRegistration"), Is.EqualTo(7));
		Assert.That(Sql(Local("client"), "SELECT CurrentRevision FROM SystemConfig"), Is.EqualTo(7));
		Assert.That(await File.ReadAllBytesAsync(snapshot), Is.EqualTo(original));
		Sql(file, "PRAGMA user_version=999");
		Assert.ThrowsAsync<IncompatibleSchemaException>(() => master.RegisterLocal(create.MasterId, Guid.NewGuid().ToString("D")));
		Assert.That(Sql(file, "SELECT COUNT(*) FROM LocalRegistration"), Is.EqualTo(1));
	}

	[Test]
	public async Task Cancellation_BeforeInstallationKeepsMasterAndRetryUsesSameRegistration()
	{
		await using ServiceProvider client = Client("client");
		await using AsyncServiceScope scope = client.CreateAsyncScope();
		ILocalSetupService setup = scope.ServiceProvider.GetRequiredService<ILocalSetupService>();
		CreateLocalParam input = await Input(scope.ServiceProvider);
		using CancellationTokenSource stop = new();
		Assert.CatchAsync<OperationCanceledException>(() => setup.Create(input,
			new CancelAt(SetupStage.PreparingLocal, stop), stop.Token));
		Assert.That(await setup.GetStartupState(), Is.EqualTo(StartupState.LocalMissing));
		string masterId = (await setup.GetMasters()).Single().Id;
		Assert.That(Sql(Master(masterId), "SELECT COUNT(*) FROM LocalRegistration WHERE SyncDateTime IS NULL"), Is.EqualTo(1));
		using CancellationTokenSource late = new();
		await setup.Connect(masterId, input.LocalDatasetKey, new CancelAt(SetupStage.InstallingLocal, late), late.Token);
		Assert.That(late.IsCancellationRequested, Is.True);
		Assert.That(Sql(Master(masterId), "SELECT COUNT(*) FROM LocalRegistration"), Is.EqualTo(1));
		Assert.That(Sql(Master(masterId), "SELECT SyncDateTime FROM LocalRegistration"), Is.Not.EqualTo(DBNull.Value));
	}

	[Test]
	public async Task FirstSynchronization_AppliesRevisionZeroEditAndRefreshesSecondClient()
	{
		await using ServiceProvider first = Client("client");
		await using AsyncServiceScope scope = first.CreateAsyncScope();
		ILocalSetupService setup = scope.ServiceProvider.GetRequiredService<ILocalSetupService>();
		await setup.Create(await Input(scope.ServiceProvider));
		string masterId = (await setup.GetMasters()).Single().Id;
		await using ServiceProvider second = Client("second");
		await using AsyncServiceScope other = second.CreateAsyncScope();
		await other.ServiceProvider.GetRequiredService<ILocalSetupService>().Connect(masterId, Guid.NewGuid().ToString("D"));
		Sql(Local("client"), "UPDATE Currency SET Name='Euro', ModificationType=1");
		foreach (ServiceProvider provider in new[] { first, second })
		{
			await using AsyncServiceScope sync = provider.CreateAsyncScope();
			SynchronizeInfo result = await sync.ServiceProvider.GetRequiredService<ISynchronizationService>().Synchronize();
			Assert.That(result.Outcome, Is.EqualTo(SynchronizationOutcome.Complete));
		}
		Assert.That(Sql(Local("second"), "SELECT Name FROM Currency"), Is.EqualTo("Euro"));
		Assert.That(Sql(Master(masterId), "SELECT CurrentRevision FROM SystemConfig"), Is.EqualTo(1));
	}

	[Test]
	public async Task FailedAcknowledgement_PreservesLocalAndRecoversWithoutRegistration()
	{
		await using ServiceProvider client = Client("client");
		await using AsyncServiceScope scope = client.CreateAsyncScope();
		ILocalSetupService setup = scope.ServiceProvider.GetRequiredService<ILocalSetupService>();
		CreateLocalParam input = await Input(scope.ServiceProvider);
		IMasterSetupService master = scope.ServiceProvider.GetRequiredService<IMasterSetupService>();
		string id = "master-42_region-2";
		await master.CreateMaster(new CreateMasterParam
		{
			MasterId = id, BaseCurrencyId = input.BaseCurrencyId, AmountPrecision = 2, RatePrecision = 4
		});
		Assert.That((await setup.GetMasters()).Single().Id, Is.EqualTo(id));
		using CancellationTokenSource signal = new();
		IStorageLock? held = null;
		using CancellationTokenRegistration registration = signal.Token.Register(() =>
			held = scope.ServiceProvider.GetRequiredService<IStorageLockFactory>()
				.TryAcquire($"Master_{id}/master.db").GetAwaiter().GetResult());
		try
		{
			Assert.ThrowsAsync<MasterBusyException>(() => setup.Connect(id, input.LocalDatasetKey,
				new CancelAt(SetupStage.Acknowledging, signal)));
			Assert.That(await setup.GetStartupState(), Is.EqualTo(StartupState.LocalAvailable));
		}
		finally
		{
			if (held is not null) { await held.DisposeAsync(); }
		}
		await using AsyncServiceScope recovery = client.CreateAsyncScope();
		SynchronizeInfo result = await recovery.ServiceProvider.GetRequiredService<ISynchronizationService>().Synchronize();
		Assert.That(result.Outcome, Is.EqualTo(SynchronizationOutcome.Complete));
		Assert.That(Sql(Master(id), "SELECT COUNT(*) FROM LocalRegistration WHERE SyncDateTime IS NOT NULL"), Is.EqualTo(1));
	}

	private sealed class CancelAt : IProgress<SetupStage>
	{
		private readonly SetupStage _target;
		private readonly CancellationTokenSource _source;

		public CancelAt(SetupStage target, CancellationTokenSource source)
		{
			_target = target;
			_source = source;
		}

		public void Report(SetupStage value)
		{
			if (value == _target)
			{
				_source.Cancel();
			}
		}
	}

	[Test]
	public async Task CorruptLocal_PreservedUntilInstallAndIncompatibleSchemaBlocksFurtherSetup()
	{
		await using ServiceProvider client = Client("one");
		await using AsyncServiceScope scope = client.CreateAsyncScope();
		ILocalSetupService setup = scope.ServiceProvider.GetRequiredService<ILocalSetupService>();
		string path = Local("one");
		Directory.CreateDirectory(Path.GetDirectoryName(path)!);
		await File.WriteAllBytesAsync(path, new byte[4096]);
		Assert.That(await setup.GetStartupState(), Is.EqualTo(StartupState.LocalCorrupted));
		Assert.CatchAsync<IOException>(() => setup.Connect(Guid.NewGuid().ToString("D"), Guid.NewGuid().ToString("D")));
		Assert.That(await File.ReadAllBytesAsync(path), Is.EqualTo(new byte[4096]));
		await setup.Create(await Input(scope.ServiceProvider));
		Sql(path, "PRAGMA user_version=999");
		Assert.ThrowsAsync<IncompatibleSchemaException>(() => setup.GetStartupState());
		CreateLocalParam input = await Input(scope.ServiceProvider);
		Assert.ThrowsAsync<IncompatibleSchemaException>(() => setup.Create(input));
		Assert.That(Sql(path, "PRAGMA user_version"), Is.EqualTo(999));
	}
}
