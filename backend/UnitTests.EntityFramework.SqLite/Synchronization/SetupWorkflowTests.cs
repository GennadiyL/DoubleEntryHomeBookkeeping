using Business.Models.Constants;
using Business.Models.Enums;
using DataAccess.Contracts;
using Exchange.Models.Setups;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using NUnit.Framework;
using Synchronization.Contracts.Services;
using Synchronization.Contracts.Services.LocalSetups;
using Synchronization.Contracts.Services.Synchronizations;
using ISync = Synchronization.Contracts.Services.ISynchronizationService;

namespace UnitTests.EntityFramework.SqLite.Synchronization;

/// <summary>
/// Exercises the SQLite installation boundary through the Databases contracts.
/// A standalone Local is published before another installation attaches to it.
/// Each client owns a separate file and persists its selection explicitly.
/// Queries verify revision zero, registration identity and preserved snapshot bytes.
/// Cancellation and lost responses must leave a recoverable publication.
/// Corrupt and incompatible files remain untouched during discovery and creation.
/// </summary>
[TestFixture(Category = "Local")]
public sealed class SetupWorkflowTests : DatabaseWorkflowTestsBase
{
	private string Master(string key) => Path.Combine(
		Server,
		StorageValues.MasterDirectoryName(key),
		StorageValues.MasterFileName);

	private static string Local(AsyncServiceScope scope, string key) =>
		scope.ServiceProvider.GetRequiredService<IDatabaseFiles>().GetLocalPath(key);

	private static ILocalSetupService Setup(AsyncServiceScope scope) =>
		scope.ServiceProvider.GetRequiredService<ILocalSetupService>();

	private static object? Sql(string file, string sql)
	{
		using SqliteConnection connection = new($"Data Source={file};Pooling=False;Mode=ReadWrite");
		connection.Open();
		using SqliteCommand command = connection.CreateCommand();
		command.CommandText = sql;
		return command.ExecuteScalar();
	}

	private async Task<string> Publish(AsyncServiceScope scope)
	{
		string key = await Create(scope.ServiceProvider, "First");
		ILocalSetupService setup = Setup(scope);
		await setup.OpenLocal(key);
		await setup.CreateMaster(key, _owner);
		return (await setup.GetMasters(_owner)).Single().Master.MasterDatasetKey;
	}

	[Test]
	public async Task CreateAndConnectInstallIndependentClientsAndAcknowledgeRevisionZero()
	{
		await using ServiceProvider first = Client("one");
		await using AsyncServiceScope scope = first.CreateAsyncScope();
		ILocalSetupService setup = Setup(scope);
		Assert.That(await setup.GetCurrentLocal(), Is.Null);
		Assert.That(await setup.GetMasters(_owner), Is.Empty);
		string master = await Publish(scope);
		string key = (await setup.GetCurrentLocal())!.LocalDatasetKey;
		string path = Local(scope, key);
		Assert.ThrowsAsync<InvalidOperationException>(() => setup.CreateMaster(key, _owner));
		Assert.That(Sql(path, "SELECT Code FROM Currency"), Is.EqualTo("EUR"));
		Assert.That(Sql(path, "SELECT Rate FROM CurrencyRate"), Is.EqualTo(10000));
		Assert.That(Sql(path, "SELECT Name FROM Account"), Is.EqualTo("Rebalancing"));
		Assert.That(Sql(path, "SELECT LocalDatasetKey FROM LocalConfig"), Is.EqualTo(key));
		await using ServiceProvider second = Client("two");
		await using AsyncServiceScope other = second.CreateAsyncScope();
		string copy = await Setup(other).ConnectLocal(
			_owner,
			master,
			"Second");
		Assert.That(copy, Is.Not.EqualTo(key));
		Assert.That(Sql(Local(other, copy), "SELECT LocalDatasetKey FROM LocalConfig"), Is.EqualTo(copy));
		Assert.That(Sql(Master(master), "SELECT COUNT(*) FROM LocalRegistration WHERE SyncRevision = 0 AND SyncDateTime IS NOT NULL"), Is.EqualTo(2));
		Assert.That(Sql(Master(master), "SELECT CurrentRevision FROM SystemConfig"), Is.EqualTo(0));
		Assert.That(Directory.GetFiles(
			Server,
			"snapshot*",
			SearchOption.AllDirectories), Is.Empty);
	}

	[Test]
	public async Task RegistrationRetryKeepsPublishedSnapshotAndValidatesSchema()
	{
		await using ServiceProvider client = Client("client");
		await using AsyncServiceScope scope = client.CreateAsyncScope();
		string id = await Publish(scope);
		string file = Master(id);
		Sql(file, "UPDATE SystemConfig SET CurrentRevision=7");
		string snapshot = Path.Combine(Path.GetDirectoryName(file)!, StorageValues.SnapshotFileName(7));
		File.Copy(file, snapshot);
		byte[] original = await File.ReadAllBytesAsync(snapshot);
		string key = Guid.NewGuid().ToString();
		Assert.That(await Admin(service => service.RegisterLocal(id, key)), Is.EqualTo(7));
		Assert.That(await Admin(service => service.RegisterLocal(id, key)), Is.EqualTo(7));
		Assert.That(Sql(file, "SELECT COUNT(*) FROM LocalRegistration"), Is.EqualTo(2));
		Assert.That(await File.ReadAllBytesAsync(snapshot), Is.EqualTo(original));
		Sql(file, "PRAGMA user_version=999");
		Assert.ThrowsAsync<Business.Models.Exceptions.IncompatibleSchemaException>(() =>
			Admin(service => service.RegisterLocal(id, Guid.NewGuid().ToString())));
		Assert.That(Sql(file, "SELECT COUNT(*) FROM LocalRegistration"), Is.EqualTo(2));
	}

	[Test]
	public async Task CancellationBeforeInstallationKeepsStandaloneAndRetryReusesPublication()
	{
		await using ServiceProvider client = Client("client");
		await using AsyncServiceScope scope = client.CreateAsyncScope();
		ILocalSetupService setup = Setup(scope);
		string key = await Create(scope.ServiceProvider, "First");
		await setup.OpenLocal(key);
		using CancellationTokenSource stop = new();
		Assert.CatchAsync<OperationCanceledException>(() => setup.CreateMaster(
			key,
			_owner,
			new CancelAt(SetupStage.PreparingLocal, stop),
			stop.Token));
		Assert.That((await setup.GetCurrentLocal())!.OwnerKey, Is.Null);
		MasterPublicInfo pending = (await setup.GetMasters(_owner)).Single().Master;
		Assert.That(pending.State, Is.EqualTo(MasterPublicState.Created));
		Assert.That(Sql(Master(pending.MasterDatasetKey), "SELECT COUNT(*) FROM LocalRegistration WHERE SyncDateTime IS NULL"), Is.EqualTo(1));
		await setup.CreateMaster(key, _owner);
		Assert.That((await setup.GetCurrentLocal())!.MasterDatasetKey, Is.EqualTo(pending.MasterDatasetKey));
		Assert.That(Sql(Master(pending.MasterDatasetKey), "SELECT COUNT(*) FROM LocalRegistration WHERE SyncDateTime IS NOT NULL"), Is.EqualTo(1));
	}

	[Test]
	public async Task FirstSynchronizationAppliesRevisionZeroEditAndRefreshesSecondClient()
	{
		await using ServiceProvider first = Client("client");
		await using AsyncServiceScope scope = first.CreateAsyncScope();
		string master = await Publish(scope);
		string key = (await Setup(scope).GetCurrentLocal())!.LocalDatasetKey;
		await using ServiceProvider second = Client("second");
		await using AsyncServiceScope other = second.CreateAsyncScope();
		string copy = await Setup(other).ConnectLocal(
			_owner,
			master,
			"Second");
		await Setup(other).OpenLocal(copy);
		Sql(Local(scope, key), "UPDATE Currency SET Name='Euro', ModificationType=1");
		foreach (ServiceProvider provider in new[] { first, second })
		{
			await using AsyncServiceScope sync = provider.CreateAsyncScope();
			SynchronizeInfo result = await sync.ServiceProvider.GetRequiredService<ISync>().Synchronize();
			Assert.That(result.Outcome, Is.EqualTo(SynchronizationOutcome.Complete));
		}
		Assert.That(Sql(Local(other, copy), "SELECT Name FROM Currency"), Is.EqualTo("Euro"));
		Assert.That(Sql(Master(master), "SELECT CurrentRevision FROM SystemConfig"), Is.EqualTo(1));
	}

	[Test]
	public async Task FailedAttachmentAcknowledgementPreservesLocalAndRecoversWithoutRegistration()
	{
		await using ServiceProvider first = Client("one");
		await using AsyncServiceScope origin = first.CreateAsyncScope();
		string id = await Publish(origin);
		await using ServiceProvider second = Client("two");
		await using AsyncServiceScope scope = second.CreateAsyncScope();
		ILocalSetupService setup = Setup(scope);
		using CancellationTokenSource late = new();
		string key = await setup.ConnectLocal(
			_owner,
			id,
			"Second",
			new CancelAt(SetupStage.Acknowledging, late),
			late.Token);
		Assert.That(late.IsCancellationRequested, Is.True);
		Assert.That(Sql(Master(id), "SELECT COUNT(*) FROM LocalRegistration WHERE SyncDateTime IS NULL"), Is.EqualTo(1));
		await setup.OpenLocal(key);
		await using AsyncServiceScope recovery = second.CreateAsyncScope();
		SynchronizeInfo result = await recovery.ServiceProvider.GetRequiredService<ISync>().Synchronize();
		Assert.That(result.Outcome, Is.EqualTo(SynchronizationOutcome.Complete));
		Assert.That(Sql(Master(id), "SELECT COUNT(*) FROM LocalRegistration WHERE SyncDateTime IS NOT NULL"), Is.EqualTo(2));
		await _remote.Received(1).RegisterLocal(
			_owner,
			id,
			key,
			Arg.Any<CancellationToken>());
	}

	[Test]
	[Platform("Win")]
	public async Task LockedLocalDoesNotHideOtherLocalsOrPermitDuplicateCreation()
	{
		await using ServiceProvider client = Client("one");
		await using AsyncServiceScope scope = client.CreateAsyncScope();
		ILocalSetupService setup = Setup(scope);
		string locked = await Create(scope.ServiceProvider, "First");
		string available = await Create(scope.ServiceProvider, "Second");
		await setup.OpenLocal(locked);
		using (File.Open(
			Local(scope, locked),
			FileMode.Open,
			FileAccess.ReadWrite,
			FileShare.None))
		{
			LocalDiscoveryInfo discovery = await setup.GetLocals();
			Assert.That(discovery.Locals.Single().LocalDatasetKey, Is.EqualTo(available));
			Assert.That(discovery.Unavailable.Single().LocalDatasetKey, Is.EqualTo(locked));
			Assert.That(discovery.Unavailable.Single().Reason, Is.EqualTo(LocalReadFailure.ReadError));
			await setup.OpenLocal(available);
			Assert.ThrowsAsync<SqliteException>(() => setup.OpenLocal(locked));
			Assert.That((await setup.GetCurrentLocal())!.LocalDatasetKey, Is.EqualTo(available));
			Assert.ThrowsAsync<SqliteException>(() => Create(scope.ServiceProvider, "First"));
		}
		LocalDiscoveryInfo recovered = await setup.GetLocals();
		Assert.That(recovered.Locals.Select(row => row.LocalDatasetKey), Is.EqualTo(new[] { locked, available }));
		Assert.That(recovered.Unavailable, Is.Empty);
	}

	[Test]
	public async Task DiscoverySkipsCorruptAndIncompatibleLocalsWithoutOverwritingEither()
	{
		await using ServiceProvider client = Client("one");
		await using AsyncServiceScope scope = client.CreateAsyncScope();
		ILocalSetupService setup = Setup(scope);
		string key = await Create(scope.ServiceProvider, "First");
		await setup.OpenLocal(key);
		string path = Local(scope, key);
		string corrupt = Local(scope, Guid.NewGuid().ToString());
		await File.WriteAllBytesAsync(corrupt, new byte[4096]);
		Sql(path, "PRAGMA user_version=999");
		Assert.That(await setup.GetCurrentLocal(), Is.Null);
		LocalDiscoveryInfo discovery = await setup.GetLocals();
		Assert.That(discovery.Locals, Is.Empty);
		Assert.That(discovery.Unavailable, Has.Count.EqualTo(2));
		Assert.ThrowsAsync<InvalidDataException>(() => setup.OpenLocal(key));
		string other = await Create(scope.ServiceProvider, "Other");
		Assert.That(other, Is.Not.EqualTo(key));
		Assert.That(await File.ReadAllBytesAsync(corrupt), Is.EqualTo(new byte[4096]));
		Assert.That(Sql(path, "PRAGMA user_version"), Is.EqualTo(999));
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
}
