using System.Data.Common;
using Exchange.Models.Synchronizations;
using Master.Impl.Operations.MasterRegistry;
using NSubstitute.Extensions;
using Administration.DataAccess.Contracts;
using Business.Models.Constants;
using Business.Models.Entities;
using Business.Models.Entities.Administration;
using Business.Models.Entities.Config;
using Business.Models.Enums;
using DataAccess.Contracts;
using DataAccess.Contracts.Commands;
using DataAccess.Core.EntityFramework.Contracts;
using Exchange.Models.Setups;
using Master.Contracts.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using NSubstitute.Core;
using NUnit.Framework;
using Shared.Contracts;
using Shared.Contracts.Storage;
using Synchronization.Contracts.Adapters;
using Synchronization.Contracts.Adapters.Master;
using Synchronization.Contracts.Services;
using Synchronization.Contracts.Services.LocalSetups;
using Synchronization.Contracts.Services.Synchronizations;
using ISync = Synchronization.Contracts.Services.ISynchronizationService;
using MasterRequests = Master.Contracts.Services.Synchronizations;
using MasterEntity = Business.Models.Entities.Administration.Master;

namespace UnitTests.EntityFramework.SqLite.Synchronization;

/// <summary>Exercises the real registry, SQLite files and domain services without a cloud host.</summary>
[TestFixture(Category = "Local")]
public sealed class DatabasesTests : DatabaseWorkflowTestsBase
{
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
		Assert.That((await setup.GetLocals()).Locals, Has.Count.EqualTo(2));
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
		SynchronizeInfo expired = await a.ServiceProvider.GetRequiredService<ISync>().Synchronize();
		Assert.That(expired.Outcome, Is.EqualTo(SynchronizationOutcome.Disconnected));
		Assert.That(expired.Reason, Is.EqualTo(SynchronizationStopReason.RegistrationRemoved));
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
	public async Task ChangingAccountPreservesLinkAndRejectsDirectCallsForAnotherOwner()
	{
		await using ServiceProvider client = Client("A");
		await using AsyncServiceScope scope = client.CreateAsyncScope();
		ILocalSetupService setup = scope.ServiceProvider.GetRequiredService<ILocalSetupService>();
		string key = await Create(scope.ServiceProvider, "First");
		await setup.OpenLocal(key);
		await setup.CreateMaster(key, _owner);
		string master = (await setup.GetCurrentLocal())!.MasterDatasetKey!;
		string original = _owner;
		_owner = Guid.NewGuid().ToString();

		ISync sync = scope.ServiceProvider.GetRequiredService<ISync>();
		Assert.That((await sync.Synchronize()).Outcome, Is.EqualTo(SynchronizationOutcome.AuthorizationRequired));
		Assert.That(await setup.GetMasters(_owner), Is.Empty);
		MasterOperationException? denied = Assert.ThrowsAsync<MasterOperationException>(() => setup.DeleteMaster(original, master));
		Assert.That(denied!.Failure, Is.EqualTo(MasterFailure.MasterUnavailable));
		denied = Assert.ThrowsAsync<MasterOperationException>(() => setup.DeleteMaster(_owner, master));
		Assert.That(denied!.Failure, Is.EqualTo(MasterFailure.MasterUnavailable));
		LocalInfo current = (await setup.GetCurrentLocal())!;
		Assert.That(current.OwnerKey, Is.EqualTo(original));
		Assert.That(current.MasterDatasetKey, Is.EqualTo(master));

		_owner = original;
		Assert.That((await sync.Synchronize()).Outcome, Is.EqualTo(SynchronizationOutcome.Complete));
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
	public async Task LostSubmissionResponseReplaysTheOriginalBatchBeforeNewOfflineEdits()
	{
		await using ServiceProvider client = Client("A");
		await using AsyncServiceScope scope = client.CreateAsyncScope();
		ILocalSetupService setup = scope.ServiceProvider.GetRequiredService<ILocalSetupService>();
		string key = await Create(scope.ServiceProvider, "First");
		await setup.OpenLocal(key);
		await setup.CreateMaster(key, _owner);
		IMasterAdapter adapter = _server.GetRequiredService<IMasterAdapter>();
		List<string[]> submissions = [];
		_remote.Configure().Synchronize(
			_owner,
			Arg.Any<SynchronizeRequest>(),
			Arg.Any<CancellationToken>()).Returns(async call =>
		{
			SynchronizeRequest request = call.Arg<SynchronizeRequest>();
			submissions.Add(request.Container.Batches.Select(batch => batch.SyncKey).ToArray());
			SynchronizeResponse response = await adapter.Synchronize(
				_owner,
				request,
				call.Arg<CancellationToken>());
			if (submissions.Count == 1)
			{
				throw new MasterRequestException(SynchronizationStopReason.ConnectionLost, "Response lost.");
			}
			return response;
		});

		await RenameCurrency(scope.ServiceProvider, "EUR 1");
		SynchronizeInfo first = await scope.ServiceProvider.GetRequiredService<ISync>().Synchronize();
		Assert.That(first.Outcome, Is.EqualTo(SynchronizationOutcome.Deferred));
		Assert.That(first.Reason, Is.EqualTo(SynchronizationStopReason.ConnectionLost));
		Assert.That((await setup.GetCurrentLocal())!.OwnerKey, Is.EqualTo(_owner));
		await using AsyncServiceScope retry = client.CreateAsyncScope();
		await RenameCurrency(retry.ServiceProvider, "EUR 2");
		SynchronizeInfo result = await retry.ServiceProvider.GetRequiredService<ISync>().Synchronize();
		Assert.That(result.Outcome, Is.EqualTo(SynchronizationOutcome.Complete));
		Assert.That(result.Revision, Is.EqualTo(2));
		Assert.That(submissions[1], Has.Length.EqualTo(2));
		Assert.That(submissions[1][0], Is.EqualTo(submissions[0].Single()));
		ILocalUnitOfWork installed = retry.ServiceProvider.GetRequiredService<IUnitOfWorkFactory>().CreateLocal();
		Assert.That((await installed.CurrencyRepo.GetAll()).Single().Name, Is.EqualTo("EUR 2"));
		Assert.That(await installed.LocalRegistrationRepo.GetAll(), Is.Empty);
		Assert.That(await installed.LocalSyncBatchRepo.GetAll(), Is.Empty);
	}

	private static async Task RenameCurrency(IServiceProvider services, string name)
	{
		ILocalUnitOfWork unit = services.GetRequiredService<IUnitOfWorkFactory>().CreateLocal();
		Currency currency = (await unit.CurrencyRepo.GetAll()).Single();
		currency.Name = name;
		currency.ModificationType = ModificationType.Content;
		unit.CurrencyRepo.Update(currency);
		await unit.SaveChanges();
	}

	private void LoseFirstAcknowledgement(bool delivered = false)
	{
		int attempts = 0;
		IMasterAdapter adapter = _server.GetRequiredService<IMasterAdapter>();
		_remote.Configure().Acknowledge(
			_owner,
			Arg.Any<AcknowledgeRequest>(),
			Arg.Any<CancellationToken>()).Returns(async call =>
		{
			bool first = ++attempts == 1;
			if (first && !delivered)
			{
				throw new IOException();
			}
			AcknowledgeResponse response = await adapter.Acknowledge(
				_owner,
				call.Arg<AcknowledgeRequest>(),
				call.Arg<CancellationToken>());
			return first ? throw new IOException() : response;
		});
	}

	[TestCase(false)]
	[TestCase(true)]
	public async Task LostAcknowledgementKeepsLinkAndOnlyUndeliveredRequestNeedsActivation(bool delivered)
	{
		await using ServiceProvider client = Client("A");
		await using AsyncServiceScope scope = client.CreateAsyncScope();
		ILocalSetupService setup = scope.ServiceProvider.GetRequiredService<ILocalSetupService>();
		string key = await Create(scope.ServiceProvider, "First");
		await setup.OpenLocal(key);
		LoseFirstAcknowledgement(delivered);
		await setup.CreateMaster(key, _owner);
		if (delivered)
		{
			_now = _now.AddDays(3);
		}
		Assert.That((await setup.GetMasters(_owner)).Single().Master.State,
			Is.EqualTo(delivered ? MasterPublicState.Active : MasterPublicState.Created));
		SynchronizeInfo result = await scope.ServiceProvider.GetRequiredService<ISync>().Synchronize();
		Assert.That(result.Outcome, Is.EqualTo(SynchronizationOutcome.Complete));
		Assert.That((await setup.GetMasters(_owner)).Single().Master.State, Is.EqualTo(MasterPublicState.Active));
	}

	[Test]
	public async Task ExpiredUnacknowledgedPublicationDetachesOnlyItsOriginatorAndPreservesOfflineEdits()
	{
		await using ServiceProvider client = Client("A");
		await using AsyncServiceScope scope = client.CreateAsyncScope();
		ILocalSetupService setup = scope.ServiceProvider.GetRequiredService<ILocalSetupService>();
		string key = await Create(scope.ServiceProvider, "First");
		await setup.OpenLocal(key);
		LoseFirstAcknowledgement();
		await setup.CreateMaster(key, _owner);
		string master = (await setup.GetCurrentLocal())!.MasterDatasetKey!;
		await RenameCurrency(scope.ServiceProvider, "Offline");
		_now = _now.AddDays(3).AddTicks(-1);
		Assert.That(await _remote.ListMasters(_owner), Has.Count.EqualTo(1));
		_now = _now.AddTicks(1);
		Assert.That(await _remote.ListMasters(_owner), Is.Empty);
		Assert.That(File.Exists(Path.Combine(
			Server,
			StorageValues.MasterDirectoryName(master),
			StorageValues.MasterFileName)), Is.False);
		MasterOperationException? denied = Assert.ThrowsAsync<MasterOperationException>(() => _remote.Download(
			_owner,
			new DownloadRequest { MasterDatasetKey = master, LocalDatasetKey = Guid.NewGuid().ToString() }));
		Assert.That(denied!.Failure, Is.EqualTo(MasterFailure.MasterUnavailable));
		denied = Assert.ThrowsAsync<MasterOperationException>(() => _remote.DeleteMaster(_owner, master));
		Assert.That(denied!.Failure, Is.EqualTo(MasterFailure.MasterUnavailable));

		await using AsyncServiceScope next = client.CreateAsyncScope();
		SynchronizeInfo result = await next.ServiceProvider.GetRequiredService<ISync>().Synchronize();
		Assert.That(result.Outcome, Is.EqualTo(SynchronizationOutcome.Disconnected));
		Assert.That(result.Reason, Is.EqualTo(SynchronizationStopReason.RegistrationRemoved));
		LocalInfo current = (await setup.GetCurrentLocal())!;
		Assert.That(current.LocalDatasetKey, Is.EqualTo(key));
		Assert.That(current.OwnerKey, Is.Null);
		Assert.That(current.MasterDatasetKey, Is.Null);
		ILocalUnitOfWork unit = next.ServiceProvider.GetRequiredService<IUnitOfWorkFactory>().CreateLocal();
		Assert.That((await unit.CurrencyRepo.GetAll()).Single().Name, Is.EqualTo("Offline"));
		await setup.CreateMaster(key, _owner);
		Assert.That((await setup.GetCurrentLocal())!.MasterDatasetKey, Is.Not.EqualTo(master));
	}

	[TestCase(false)]
	[TestCase(true)]
	[Platform("Win")]
	public async Task FailedExpiryCleanupRetriesOnNextListOrCreate(bool retryOnCreate)
	{
		await using ServiceProvider client = Client("A");
		await using AsyncServiceScope scope = client.CreateAsyncScope();
		ILocalSetupService setup = scope.ServiceProvider.GetRequiredService<ILocalSetupService>();
		string key = await Create(scope.ServiceProvider, "First");
		await setup.OpenLocal(key);
		LoseFirstAcknowledgement();
		await setup.CreateMaster(key, _owner);
		string master = (await setup.GetCurrentLocal())!.MasterDatasetKey!;
		string directory = Path.Combine(Server, StorageValues.MasterDirectoryName(master));
		string database = Path.Combine(directory, StorageValues.MasterFileName);
		string snapshot = Path.Combine(directory, StorageValues.SnapshotFileName(0));
		File.Copy(database, snapshot);

		await using AsyncServiceScope check = _server.CreateAsyncScope();
		IAdministrationUnitOfWork registry = check.ServiceProvider.GetRequiredService<IAdministrationUnitOfWork>();
		Owner owner = (await registry.OwnerRepo.GetByOwnerKey(_owner))!;
		async Task<MasterState> State() => (await registry.MasterRepo.GetById(owner.Id, Guid.Parse(master)))!.State;

		_now = _now.AddDays(3);
		using (File.Open(
			retryOnCreate ? snapshot : database,
			FileMode.Open,
			FileAccess.Read,
			FileShare.None))
		{
			Assert.That(await _remote.ListMasters(_owner), Is.Empty);
			Assert.That(await State(), Is.EqualTo(MasterState.Expired));
			Assert.That(File.Exists(database), Is.True);
			Assert.That(File.Exists(snapshot), Is.EqualTo(retryOnCreate));
			SynchronizeInfo result = await scope.ServiceProvider.GetRequiredService<ISync>().Synchronize();
			Assert.That(result.Reason, Is.EqualTo(SynchronizationStopReason.RegistrationRemoved));
			Assert.That(result.Outcome, Is.EqualTo(SynchronizationOutcome.Disconnected));
		}

		if (retryOnCreate)
		{
			await setup.CreateMaster(key, _owner);
			Assert.That((await setup.GetCurrentLocal())!.MasterDatasetKey, Is.Not.EqualTo(master));
		}
		else
		{
			Assert.That(await _remote.ListMasters(_owner), Is.Empty);
		}
		Assert.That(await State(), Is.EqualTo(MasterState.Purged));
		Assert.That(File.Exists(database), Is.False);
		Assert.That(File.Exists(snapshot), Is.False);
		Assert.That(await _remote.ListMasters(_owner), Has.Count.EqualTo(retryOnCreate ? 1 : 0));
	}

	[TestCase(true)]
	[TestCase(false)]
	public async Task ReenableAfterUnacknowledgedDisconnectCreatesFreshMaster(bool deliverNotice)
	{
		await using ServiceProvider client = Client("A");
		await using AsyncServiceScope scope = client.CreateAsyncScope();
		ILocalSetupService setup = scope.ServiceProvider.GetRequiredService<ILocalSetupService>();
		string key = await Create(scope.ServiceProvider, "First");
		await setup.OpenLocal(key);
		LoseFirstAcknowledgement();
		await setup.CreateMaster(key, _owner);
		string previous = (await setup.GetCurrentLocal())!.MasterDatasetKey!;
		ILocalUnitOfWork linked = scope.ServiceProvider.GetRequiredService<IUnitOfWorkFactory>().CreateLocal(key);
		DateTime published = (await linked.LocalConfigRepo.GetAll()).Single().LastLocalEdit;
		TaskCompletionSource notified = new(TaskCreationOptions.RunContinuationsAsynchronously);
		_remote.Configure().UnregisterLocal(
			_owner,
			previous,
			key,
			Arg.Any<CancellationToken>()).Returns(async _ =>
		{
			if (deliverNotice)
			{
				await _server.GetRequiredService<IMasterAdapter>().UnregisterLocal(
					_owner,
					previous,
					key);
			}
			notified.SetResult();
		});
		_now = published.AddMinutes(-1);
		await setup.DisconnectLocal(key);
		await notified.Task.WaitAsync(TimeSpan.FromSeconds(10));
		await setup.DisconnectLocal(key);

		await using ServiceProvider restarted = Client("A");
		await using AsyncServiceScope next = restarted.CreateAsyncScope();
		ILocalSetupService reopened = next.ServiceProvider.GetRequiredService<ILocalSetupService>();
		Assert.That((await reopened.GetCurrentLocal())!.MasterDatasetKey, Is.Null);
		ILocalUnitOfWork detached = next.ServiceProvider.GetRequiredService<IUnitOfWorkFactory>().CreateLocal(key);
		Assert.That((await detached.LocalConfigRepo.GetAll()).Single().LastLocalEdit, Is.EqualTo(published.AddTicks(1)));
		await reopened.CreateMaster(key, _owner);
		MasterInfo current = (await reopened.GetMasters(_owner)).Single();
		Assert.That(current.Master.MasterDatasetKey, Is.Not.EqualTo(previous));
		Assert.That(current.Master.State, Is.EqualTo(MasterPublicState.Active));
		Assert.That(current.MatchingLocal?.LocalDatasetKey, Is.EqualTo(key));
	}

	[Test]
	public async Task SecondCreateWaitsForPublicationAndReusesTheFirstMaster()
	{
		await using ServiceProvider client = Client("A");
		await using AsyncServiceScope scope = client.CreateAsyncScope();
		string key = await Create(scope.ServiceProvider, "First");
		ILocalUnitOfWork unit = scope.ServiceProvider.GetRequiredService<IUnitOfWorkFactory>().CreateLocal(key);
		ICreateBackupCommand backup = scope.ServiceProvider.GetRequiredService<ICreateBackupCommand>();
		await using Stream first = await backup.CreateBackup(unit);
		await using Stream second = new MemoryStream();
		await first.CopyToAsync(second);
		first.Position = second.Position = 0;
		TaskCompletionSource staged = new(TaskCreationOptions.RunContinuationsAsynchronously);
		TaskCompletionSource resume = new(TaskCreationOptions.RunContinuationsAsynchronously);
		SaveChangesInterceptor interceptor = OnStaged(token =>
		{
			staged.TrySetResult();
			return resume.Task.WaitAsync(token);
		});
		await using ServiceProvider server = ServerProvider(null, interceptor);
		IMasterAdapter adapter = server.GetRequiredService<IMasterAdapter>();
		using CancellationTokenSource timeout = new(TimeSpan.FromSeconds(15));
		Task<string> creating = adapter.CreateMaster(
			_owner,
			new CreateMasterParam { LocalDatasetKey = key, Snapshot = first },
			timeout.Token);
		await staged.Task.WaitAsync(timeout.Token);
		Task<string> retry = adapter.CreateMaster(
			_owner,
			new CreateMasterParam { LocalDatasetKey = key, Snapshot = second },
			timeout.Token);
		try
		{
			Assert.That(retry.IsCompleted, Is.False);
			Assert.That(second.Position, Is.Zero);
			Assert.That(Directory.GetDirectories(Server), Is.Empty);
		}
		finally
		{
			resume.TrySetResult();
		}
		string published = await creating;
		Assert.That(await retry, Is.EqualTo(published));
		Assert.That((await adapter.ListMasters(_owner)).Single().MasterDatasetKey, Is.EqualTo(published));
	}

	private static SaveChangesInterceptor OnStaged(Func<CancellationToken, Task> action)
	{
		SaveChangesInterceptor interceptor = Substitute.ForPartsOf<SaveChangesInterceptor>();
		interceptor.SavedChangesAsync(
			Arg.Any<SaveChangesCompletedEventData>(),
			Arg.Any<int>(),
			Arg.Any<CancellationToken>()).Returns(async ValueTask<int> (CallInfo call) =>
		{
			DbContext context = call.Arg<SaveChangesCompletedEventData>().Context!;
			if (context.ChangeTracker.Entries<MasterEntity>().Any(entry => entry.Entity.State == MasterState.New))
			{
				await action(call.Arg<CancellationToken>());
			}
			return call.Arg<int>();
		});
		return interceptor;
	}

	[TestCase(true)]
	[TestCase(false)]
	public async Task CancelledPublicationCleansUpOnlyWhileItOwnsTheLock(bool loseLease)
	{
		await using ServiceProvider client = Client("A");
		await using AsyncServiceScope scope = client.CreateAsyncScope();
		string key = await Create(scope.ServiceProvider, "First");
		ILocalUnitOfWork unit = scope.ServiceProvider.GetRequiredService<IUnitOfWorkFactory>().CreateLocal(key);
		await using Stream snapshot = await scope.ServiceProvider.GetRequiredService<ICreateBackupCommand>().CreateBackup(unit);
		using CancellationTokenSource request = new();
		using CancellationTokenSource lost = new();
		IStorageLock lease = Substitute.For<IStorageLock>();
		lease.CancellationToken.Returns(lost.Token);
		IStorageLockFactory locks = Substitute.For<IStorageLockFactory>();
		locks.Acquire($"locks/{_owner}.lock", request.Token).Returns(lease);
		SaveChangesInterceptor interceptor = OnStaged(_ => (loseLease ? lost : request).CancelAsync());
		await using ServiceProvider server = ServerProvider(locks, interceptor);
		CreateMasterParam create = new() { LocalDatasetKey = key, Snapshot = snapshot };
		IMasterAdapter adapter = server.GetRequiredService<IMasterAdapter>();
		Assert.CatchAsync<OperationCanceledException>(() => adapter.CreateMaster(
			_owner,
			create,
			request.Token));
		await lease.Received(1).DisposeAsync();
		Assert.That(Directory.GetDirectories(Server), Is.Empty);
		await using AsyncServiceScope check = _server.CreateAsyncScope();
		IAdministrationUnitOfWork registry = check.ServiceProvider.GetRequiredService<IAdministrationUnitOfWork>();
		Owner owner = (await registry.OwnerRepo.GetByOwnerKey(_owner))!;
		Task<IReadOnlyList<MasterEntity>> Pending() => registry.MasterRepo.GetByOwner(
			owner.Id,
			MasterState.New,
			default);
		Assert.That(await Pending(), Has.Count.EqualTo(loseLease ? 1 : 0));
		snapshot.Position = 0;
		string published = await _remote.CreateMaster(_owner, create);
		Assert.That(await Pending(), Is.Empty);
		Assert.That((await _remote.ListMasters(_owner)).Single().MasterDatasetKey, Is.EqualTo(published));
	}

	[Test]
	public async Task BothServicesWaitForTheSameOwnerAcrossMastersAndAllowOtherOwners()
	{
		IStorageLockFactory locks = _server.GetRequiredService<IStorageLockFactory>();
		string owner = _owner;
		string first = Guid.NewGuid().ToString();
		string second = Guid.NewGuid().ToString();
		string local = Guid.NewGuid().ToString();
		using CancellationTokenSource waiting = new(TimeSpan.FromSeconds(15));
		CancellationToken token = waiting.Token;
		SynchronizeRequest sync = new()
		{
			Container = new SyncContainer
			{
				MasterDatasetKey = first,
				LocalDatasetKey = local,
				FormatVersion = SyncContainer.CurrentFormatVersion,
				SchemaVersion = 1
			}
		};
		DownloadRequest download = new() { LocalDatasetKey = local, MasterDatasetKey = second };
		AcknowledgeRequest receipt = new() { LocalDatasetKey = local, MasterDatasetKey = first };
		CreateMasterParam create = new() { LocalDatasetKey = local, Snapshot = Stream.Null };
		Task<IReadOnlyList<MasterPublicInfo>> next;
		await using (await locks.Acquire($"locks/{owner}.lock", token))
		{
			Task[] calls =
			[
				_remote.ListMasters(owner, token),
				_remote.CreateMaster(
					owner,
					create,
					token),
				_remote.RegisterLocal(
					owner,
					first,
					local,
					token),
				_remote.UnregisterLocal(
					owner,
					second,
					local,
					token),
				_remote.DeleteMaster(
					owner,
					second,
					token),
				_remote.Synchronize(
					owner,
					sync,
					token),
				_remote.Download(
					owner,
					download,
					token),
				_remote.Acknowledge(
					owner,
					receipt,
					token)
			];
			Assert.That(calls.All(call => !call.IsCompleted), Is.True);
			_owner = Guid.NewGuid().ToString();
			Assert.That(await _remote.ListMasters(_owner, token), Is.Empty);
			_owner = owner;
			await waiting.CancelAsync();
			foreach (Task call in calls)
			{
				Assert.CatchAsync<OperationCanceledException>(() => call);
			}
			next = _remote.ListMasters(owner);
			Assert.That(next.IsCompleted, Is.False);
		}
		Assert.That(await next.WaitAsync(TimeSpan.FromSeconds(5)), Is.Empty);
	}

	[Test]
	public async Task ConcurrentFirstCreateUsesTheCommittedOwnerAndReconcilesAnInterruptedPublication()
	{
		await using ServiceProvider client = Client("A");
		await using AsyncServiceScope scope = client.CreateAsyncScope();
		string key = await Create(scope.ServiceProvider, "First");
		ILocalUnitOfWork unit = scope.ServiceProvider.GetRequiredService<IUnitOfWorkFactory>().CreateLocal(key);
		await using Stream snapshot = await scope.ServiceProvider.GetRequiredService<ICreateBackupCommand>().CreateBackup(unit);
		Owner winner = new() { Id = Guid.NewGuid(), OwnerKey = _owner };
		MasterEntity unfinished = new()
		{
			Id = Guid.NewGuid(),
			OwnerId = winner.Id,
			OriginatorKey = key,
			State = MasterState.New,
			LastOriginatorEdit = _now
		};
		await using AsyncServiceScope competitor = _server.CreateAsyncScope();
		IAdministrationUnitOfWork registry = competitor.ServiceProvider.GetRequiredService<IAdministrationUnitOfWork>();
		ConcurrentOwnerInsertInterceptor interceptor = new(
			registry,
			winner,
			unfinished);
		await using ServiceProvider server = ServerProvider(null, interceptor);
		IMasterAdapter adapter = server.GetRequiredService<IMasterAdapter>();
		string master = await adapter.CreateMaster(_owner, new CreateMasterParam { LocalDatasetKey = key, Snapshot = snapshot });
		Assert.That(await registry.MasterRepo.GetById(winner.Id, unfinished.Id), Is.Null);
		MasterEntity? published = await registry.MasterRepo.GetById(winner.Id, Guid.Parse(master));
		Assert.That(published?.State, Is.EqualTo(MasterState.Created));
		Assert.That(published?.OriginatorKey, Is.EqualTo(key));
	}

	[TestCase(true)]
	[TestCase(false)]
	public async Task ReplacementCannotUndoActivationOrDeletion(bool activate)
	{
		await using ServiceProvider client = Client("A");
		await using AsyncServiceScope scope = client.CreateAsyncScope();
		IServiceProvider services = scope.ServiceProvider;
		string key = await Create(services, "First");
		await services.GetRequiredService<ILocalSetupService>().OpenLocal(key);
		ILocalUnitOfWork unit = services.GetRequiredService<IUnitOfWorkFactory>().CreateLocal();
		ICreateBackupCommand backup = services.GetRequiredService<ICreateBackupCommand>();
		await using Stream snapshot = await backup.CreateBackup(unit);
		string first = await _remote.CreateMaster(_owner, new CreateMasterParam { LocalDatasetKey = key, Snapshot = snapshot });
		await RenameCurrency(services, "Second");
		await using Stream updated = await backup.CreateBackup(unit);
		DbTransactionInterceptor interceptor = Substitute.ForPartsOf<DbTransactionInterceptor>();
		interceptor.TransactionStartingAsync(
			Arg.Any<DbConnection>(),
			Arg.Any<TransactionStartingEventData>(),
			Arg.Any<InterceptionResult<DbTransaction>>(),
			Arg.Any<CancellationToken>()).Returns(async ValueTask<InterceptionResult<DbTransaction>> (CallInfo call) =>
		{
			if (Directory.GetFiles(
				Server,
				StorageValues.MasterFileName,
				SearchOption.AllDirectories).Length == 2)
			{
				if (activate)
				{
					await _remote.Acknowledge(_owner, new AcknowledgeRequest { LocalDatasetKey = key, MasterDatasetKey = first });
				}
				else
				{
					await _remote.DeleteMaster(_owner, first);
				}
			}
			return call.Arg<InterceptionResult<DbTransaction>>();
		});
		await using ServiceProvider server = ServerProvider(null, interceptor);
		CreateMasterParam replacement = new() { LocalDatasetKey = key, Snapshot = updated };
		IMasterAdapter adapter = server.GetRequiredService<IMasterAdapter>();
		MasterOperationException? rejected = Assert.ThrowsAsync<MasterOperationException>(() => adapter.CreateMaster(_owner, replacement));
		Assert.That(rejected!.Failure, Is.EqualTo(MasterFailure.MasterUnavailable));
		IReadOnlyList<MasterPublicInfo> visible = await _remote.ListMasters(_owner);
		Assert.That(visible, Has.Count.EqualTo(activate ? 1 : 0));
		if (activate)
		{
			Assert.That(visible.Single().MasterDatasetKey, Is.EqualTo(first));
			Assert.That(visible.Single().State, Is.EqualTo(MasterPublicState.Active));
		}
		Assert.That(Directory.GetFiles(
			Server,
			StorageValues.MasterFileName,
			SearchOption.AllDirectories), Has.Length.EqualTo(visible.Count));
	}

	[Test]
	public async Task LateAcknowledgementCannotRenewAnExpiredRegistration()
	{
		await using ServiceProvider client = Client("A");
		await using AsyncServiceScope scope = client.CreateAsyncScope();
		ILocalSetupService setup = scope.ServiceProvider.GetRequiredService<ILocalSetupService>();
		string key = await Create(scope.ServiceProvider, "First");
		await setup.OpenLocal(key);
		await setup.CreateMaster(key, _owner);
		string master = (await setup.GetCurrentLocal())!.MasterDatasetKey!;
		AcknowledgeRequest receipt = new() { MasterDatasetKey = master, LocalDatasetKey = key };
		_now = _now.AddDays(90);
		Assert.That((await _remote.Acknowledge(_owner, receipt)).IsSuccess, Is.True);
		_now = _now.AddDays(90).AddTicks(1);
		MasterOperationException? expired = Assert.ThrowsAsync<MasterOperationException>(() => _remote.Acknowledge(_owner, receipt));
		Assert.That(expired!.Failure, Is.EqualTo(MasterFailure.RegistrationRemoved));
		SynchronizeInfo result = await scope.ServiceProvider.GetRequiredService<ISync>().Synchronize();
		Assert.That(result.Outcome, Is.EqualTo(SynchronizationOutcome.Disconnected));
		Assert.That(result.Reason, Is.EqualTo(SynchronizationStopReason.RegistrationRemoved));
	}

	[Test]
	public async Task PublicationDeletionAndFailedDownloadsAcquireOnlyTheAuthenticatedOwnerLock()
	{
		IStorageLockFactory local = _server.GetRequiredService<IStorageLockFactory>();
		IStorageLockFactory locks = Substitute.For<IStorageLockFactory>();
		locks.Acquire(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(call =>
			local.Acquire(call.Arg<string>(), call.Arg<CancellationToken>()));
		await using ServiceProvider server = ServerProvider(locks, null);
		await using AsyncServiceScope request = server.CreateAsyncScope();
		IMasterAdministrationService admin = request.ServiceProvider.GetRequiredService<IMasterAdministrationService>();
		await using ServiceProvider client = Client("A");
		await using AsyncServiceScope scope = client.CreateAsyncScope();
		string key = await Create(scope.ServiceProvider, "First");
		ILocalUnitOfWork unit = scope.ServiceProvider.GetRequiredService<IUnitOfWorkFactory>().CreateLocal(key);
		await using Stream snapshot = await scope.ServiceProvider.GetRequiredService<ICreateBackupCommand>().CreateBackup(unit);
		string master = await admin.CreateMaster(new CreateMasterParam { LocalDatasetKey = key, Snapshot = snapshot });
		await admin.DeleteMaster(master);
		await admin.DeleteMaster(master);
		await using AsyncServiceScope retry = server.CreateAsyncScope();
		IMasterService service = retry.ServiceProvider.GetRequiredService<IMasterService>();
		MasterRequests.DownloadRequest download = new() { LocalDatasetKey = key, MasterDatasetKey = master };
		MasterOperationException? error = Assert.ThrowsAsync<MasterOperationException>(() => service.Download(download));
		Assert.That(error!.Failure, Is.EqualTo(MasterFailure.MasterDeleted));
		await locks.Received(4).Acquire($"locks/{_owner}.lock", Arg.Any<CancellationToken>());
		_owner = Guid.NewGuid().ToString();
		error = Assert.ThrowsAsync<MasterOperationException>(() => service.Download(download));
		Assert.That(error!.Failure, Is.EqualTo(MasterFailure.MasterUnavailable));
		await locks.Received(1).Acquire($"locks/{_owner}.lock", Arg.Any<CancellationToken>());
		Assert.That(locks.ReceivedCalls().Count(), Is.EqualTo(5));
	}

	[Test]
	public async Task EditBetweenConfigurationReadAndBackupPreservesLocalAndReusesPublicationOnRetry()
	{
		await using ServiceProvider writer = Client("A");
		await using AsyncServiceScope edit = writer.CreateAsyncScope();
		ICreateBackupCommand original = edit.ServiceProvider.GetRequiredService<ICreateBackupCommand>();
		ICreateBackupCommand backup = Substitute.For<ICreateBackupCommand>();
		await using ServiceProvider client = Client("A", backup);
		await using AsyncServiceScope scope = client.CreateAsyncScope();
		ILocalSetupService setup = scope.ServiceProvider.GetRequiredService<ILocalSetupService>();
		string key = await Create(scope.ServiceProvider, "Origin");
		await setup.OpenLocal(key);
		int attempts = 0;
		backup.CreateBackup(Arg.Any<ILocalUnitOfWork>(), Arg.Any<CancellationToken>()).Returns(async call =>
		{
			if (++attempts == 1)
			{
				ILocalUnitOfWork unit = edit.ServiceProvider.GetRequiredService<IUnitOfWorkFactory>().CreateLocal(key);
				Currency currency = (await unit.CurrencyRepo.GetAll()).Single();
				currency.Name = "Before backup";
				unit.CurrencyRepo.Update(currency);
				await unit.SaveChanges();
			}
			return await original.CreateBackup(call.Arg<ILocalUnitOfWork>(), call.Arg<CancellationToken>());
		});

		Assert.ThrowsAsync<InvalidOperationException>(() => setup.CreateMaster(key, _owner));
		Assert.That((await setup.GetCurrentLocal())!.OwnerKey, Is.Null);
		MasterPublicInfo pending = (await setup.GetMasters(_owner)).Single().Master;
		Assert.That(pending.State, Is.EqualTo(MasterPublicState.Created));
		await setup.CreateMaster(key, _owner);
		LocalInfo installed = (await setup.GetCurrentLocal())!;
		Assert.That(installed.MasterDatasetKey, Is.EqualTo(pending.MasterDatasetKey));
		Assert.That(installed.LocalDatasetKey, Is.EqualTo(key));
		ILocalUnitOfWork current = scope.ServiceProvider.GetRequiredService<IUnitOfWorkFactory>().CreateLocal();
		Assert.That((await current.CurrencyRepo.GetAll()).Single().Name, Is.EqualTo("Before backup"));
		Assert.That((await setup.GetMasters(_owner)).Single().Master.State, Is.EqualTo(MasterPublicState.Active));
	}

	[Test]
	public async Task PublicationPreservesSettingsChangedWhileDownloading()
	{
		await using ServiceProvider client = Client("A");
		await using AsyncServiceScope scope = client.CreateAsyncScope();
		ILocalSetupService setup = scope.ServiceProvider.GetRequiredService<ILocalSetupService>();
		string key = await Create(scope.ServiceProvider, "First");
		await setup.OpenLocal(key);
		IMasterAdapter adapter = _server.GetRequiredService<IMasterAdapter>();
		_remote.Configure().Download(
			_owner,
			Arg.Any<DownloadRequest>(),
			Arg.Any<CancellationToken>()).Returns(async call =>
		{
			await using AsyncServiceScope edit = client.CreateAsyncScope();
			ILocalUnitOfWork unit = edit.ServiceProvider.GetRequiredService<IUnitOfWorkFactory>().CreateLocal();
			LocalConfig settings = (await unit.LocalConfigRepo.GetAll()).Single();
			settings.SyncTrigger = SyncTrigger.OnExit;
			unit.LocalConfigRepo.Update(settings);
			await unit.SaveChanges();
			return await adapter.Download(
				_owner,
				call.Arg<DownloadRequest>(),
				call.Arg<CancellationToken>());
		});
		await setup.CreateMaster(key, _owner);
		ILocalUnitOfWork installed = scope.ServiceProvider.GetRequiredService<IUnitOfWorkFactory>().CreateLocal();
		Assert.That((await installed.LocalConfigRepo.GetAll()).Single().SyncTrigger, Is.EqualTo(SyncTrigger.OnExit));
		Assert.That((await setup.GetCurrentLocal())!.OwnerKey, Is.EqualTo(_owner));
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
		IMasterAdapter sync = _server.GetRequiredService<IMasterAdapter>();
		List<string> keys = [];
		_remote.Configure().Download(_owner, Arg.Any<DownloadRequest>(), Arg.Any<CancellationToken>())
			.Returns(call =>
			{
				DownloadRequest request = call.Arg<DownloadRequest>();
				keys.Add(request.LocalDatasetKey);
				return keys.Count == 1 ? Task.FromException<DownloadResponse>(new IOException()) : sync.Download(
					_owner,
					request,
					call.Arg<CancellationToken>());
			});
		Assert.ThrowsAsync<IOException>(async () => await other.ConnectLocal(_owner, master, "Copy"));
		string copy = await other.ConnectLocal(_owner, master, "Copy");
		Assert.That(keys, Has.Count.EqualTo(2));
		Assert.That(keys[0], Is.Not.EqualTo(copy));
		Assert.That(keys[1], Is.EqualTo(copy));
		await other.OpenLocal(copy);
		await RenameCurrency(b.ServiceProvider, "Local");
		await setup.DeleteMaster(_owner, master);
		SynchronizeInfo deleted = await b.ServiceProvider.GetRequiredService<ISync>().Synchronize();
		Assert.That(deleted.Outcome, Is.EqualTo(SynchronizationOutcome.Disconnected));
		Assert.That(deleted.Reason, Is.EqualTo(SynchronizationStopReason.MasterDeleted));
		Assert.That((await other.GetCurrentLocal())!.MasterDatasetKey, Is.Null);
		ILocalUnitOfWork detached = b.ServiceProvider.GetRequiredService<IUnitOfWorkFactory>().CreateLocal();
		Assert.That((await detached.LocalConfigRepo.GetAll()).Single().LocalDatasetKey, Is.EqualTo(copy));
		Assert.That((await detached.CurrencyRepo.GetAll()).Single().Name, Is.EqualTo("Local"));
		Assert.That(await detached.LocalJsonRepo.GetAll(), Is.Empty);
		Assert.That(await detached.CurrencyRepo.GetChanges(), Is.Empty);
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
