using static UnitTests.Master.MasterAccessSetup;
using Shared.Contracts;
using Business.Models.Entities.Config;
using Business.Models.Entities.Synchronizations;
using Business.Models.Exceptions;
using DataAccess.Contracts;
using DataAccess.Contracts.Commands;
using DataAccess.Core.Entities;
using Master.Contracts.Services;
using Master.Contracts.Services.Synchronizations;
using Master.Impl;
using Master.Impl.Operations.ApplySyncBatch;
using Master.Impl.Operations.MasterStorage;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using NUnit.Framework;
using Shared.Contracts.Storage;
using Shared.Impl;

namespace UnitTests.Master;

/// <summary>
/// Verifies acknowledgement transactions and storage ownership during failures.
/// Resolves the service through its normal dependency injection registration.
/// Substituted persistence exposes commit, rollback and publication boundaries.
/// Request cancellation and ownership loss must stop work before publication.
/// Persistence errors roll back with an uncancelled cleanup token.
/// Publication failures propagate after commit without attempting rollback.
/// Cleanup closes the database before storage disposal and access release.
/// These tests require no database files or remote infrastructure.
/// </summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1001", Justification = "NUnit TearDown disposes the provider and cancellation source.")]
[TestFixture(Category = "Local")]
public sealed class MasterAcknowledgeAccessTests
{
	private ServiceProvider _provider = null!;
	private IMasterUnitOfWork _unit = null!;
	private IUnitOfWorkFactory _factory = null!;
	private ICreateSnapshotCommand _snapshot = null!;
	private IMasterStorageOperation _storage = null!;
	private IStorageLockFactory _locks = null!;
	private IStorageLock _access = null!;
	private CancellationTokenSource _lost = null!;
	private LocalRegistration _local = null!;
	private readonly List<string> _events = [];
	private static readonly string[] CleanupEvents = ["database-close", "storage-dispose", "release"];
	private static readonly string[] RollbackEvents = ["rollback", "database-close", "storage-dispose", "release"];
	private static readonly string[] SuccessEvents = ["commit", "snapshot", "publish", "database-close", "storage-dispose", "release"];

	[SetUp]
	public void SetUp()
	{
		_events.Clear();
		_unit = Substitute.For<IMasterUnitOfWork>();
		_unit.MasterDatasetKey.Returns(MasterKey);
		_factory = Substitute.For<IUnitOfWorkFactory>();
		_factory.CreateMaster(MasterKey).Returns(_unit);
		_snapshot = Substitute.For<ICreateSnapshotCommand>();
		_storage = Substitute.For<IMasterStorageOperation>();
		_locks = Substitute.For<IStorageLockFactory>();
		_access = Substitute.For<IStorageLock>();
		_lost = new CancellationTokenSource();
		_access.CancellationToken.Returns(_lost.Token);
		_locks.AcquireNamed(OwnerLock, Arg.Any<CancellationToken>()).Returns(_access);
		_storage.DownloadMaster(
			MasterKey,
			Arg.Any<string>(),
			Arg.Any<CancellationToken>()).Returns(Task.CompletedTask);
		_unit.BeginTransaction(Arg.Any<CancellationToken>()).Returns(Substitute.For<IUnitOfWorkTransaction>());
		_unit.SystemConfigRepo.GetAll(Arg.Any<CancellationToken>())
			.Returns(new[] { new SystemConfig { OwnerKey = OwnerKey, MasterDatasetKey = MasterKey, CurrentRevision = 7 } });
		_local = new LocalRegistration { Id = Guid.NewGuid(), LocalDatasetKey = LocalKey };
		_unit.LocalRegistrationRepo.GetByLocalDatasetKey(LocalKey, Arg.Any<CancellationToken>()).Returns(_local);
		RecordCleanup();
		ServiceCollection services = new();
		services.AddSharedModule();
		services.AddMasterModule();
		services.AddOwnerRegistry();
		services.AddSingleton(Substitute.For<ICleanDataFilesCommand>());
		services.AddSingleton(_factory);
		services.AddSingleton(_snapshot);
		services.AddSingleton(_storage);
		services.AddSingleton(_locks);
		services.AddSingleton(Substitute.For<IApplySyncBatchOperation>());
		_provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
	}

	[TearDown]
	public void TearDown()
	{
		_provider?.Dispose();
		_lost?.Dispose();
	}

	[Test]
	public async Task CancelledWaitDoesNotOpenTheMaster()
	{
		using CancellationTokenSource caller = new();
		TaskCompletionSource<IStorageLock> waiting = new(TaskCreationOptions.RunContinuationsAsynchronously);
		_locks.AcquireNamed(OwnerLock, caller.Token).Returns(waiting.Task.WaitAsync(caller.Token));
		Task pending = Acknowledge(caller.Token);
		Assert.That(pending.IsCompleted, Is.False);
		caller.Cancel();
		Assert.CatchAsync<OperationCanceledException>(() => pending);
		await _storage.DidNotReceiveWithAnyArgs().DownloadMaster(
			default!,
			default!,
			default);
		await _unit.DidNotReceiveWithAnyArgs().BeginTransaction(default);
	}

	[Test]
	public async Task PreCancelledRequestDoesNotAcquireAccess()
	{
		Assert.CatchAsync<OperationCanceledException>(() => Acknowledge(new CancellationToken(true)));
		await _locks.DidNotReceiveWithAnyArgs().AcquireNamed(default!, default);
	}

	[TestCase(false)]
	[TestCase(true)]
	public async Task CancellationBeforeCommitRollsBackBeforeReleasingAccess(bool ownershipLost)
	{
		using CancellationTokenSource caller = new();
		_unit.SaveChanges(Arg.Any<CancellationToken>()).Returns(_ =>
		{
			(ownershipLost ? _lost : caller).Cancel();
			return Task.CompletedTask;
		});
		Assert.CatchAsync<OperationCanceledException>(() => Acknowledge(caller.Token));
		await _unit.Received(1).RollbackTransaction(Arg.Any<IUnitOfWorkTransaction>(), CancellationToken.None);
		await _unit.DidNotReceiveWithAnyArgs().CommitTransaction(default!, default);
		await _storage.DidNotReceiveWithAnyArgs().UploadMaster(
			default!,
			default!,
			default);
		Assert.That(_events, Is.EqualTo(RollbackEvents));
	}

	[Test]
	public async Task SaveFailureRollsBackAndPropagates()
	{
		IOException failure = new("Save failed.");
		_unit.SaveChanges(Arg.Any<CancellationToken>()).ThrowsAsync(failure);
		Assert.That(Assert.ThrowsAsync<IOException>(() => Acknowledge()), Is.SameAs(failure));
		await _unit.Received(1).RollbackTransaction(Arg.Any<IUnitOfWorkTransaction>(), CancellationToken.None);
		await _storage.DidNotReceiveWithAnyArgs().UploadMaster(
			default!,
			default!,
			default);
		Assert.That(_events.TakeLast(3), Is.EqualTo(CleanupEvents));
	}

	[TestCase(false)]
	[TestCase(true)]
	public async Task PublicationFailureDoesNotRollBackCommittedAcknowledgement(bool snapshotFailure)
	{
		IOException failure = new("Publication failed.");
		if (snapshotFailure)
		{
			_snapshot.CreateSnapshot(Arg.Any<string>(), Arg.Any<CancellationToken>()).ThrowsAsync(failure);
		}
		else
		{
			_storage.UploadMaster(
				MasterKey,
				Arg.Any<string>(),
				Arg.Any<CancellationToken>()).ThrowsAsync(failure);
		}
		Assert.That(Assert.ThrowsAsync<IOException>(() => Acknowledge()), Is.SameAs(failure));
		await _unit.Received(1).CommitTransaction(Arg.Any<IUnitOfWorkTransaction>(), Arg.Any<CancellationToken>());
		await _unit.DidNotReceiveWithAnyArgs().RollbackTransaction(default!, default);
		Assert.That(_events.TakeLast(3), Is.EqualTo(CleanupEvents));
	}

	[Test]
	public async Task RepeatedReceiptRefreshesActivityAndPublishes()
	{
		_local.SyncRevision = 5;
		_local.SyncDateTime = DateTime.UnixEpoch;
		Assert.That((await Acknowledge()).IsSuccess, Is.True);
		Assert.That(_local.SyncDateTime, Is.GreaterThan(DateTime.UnixEpoch));
		Assert.That(_events, Is.EqualTo(SuccessEvents));
	}

	[Test]
	public async Task OlderReceiptDoesNotSaveOrPublish()
	{
		_local.SyncRevision = 7;
		_local.SyncDateTime = new DateTime(2026, 10, 25, 12, 0, 0, DateTimeKind.Utc);
		Assert.That((await Acknowledge()).IsSuccess, Is.True);
		await _unit.DidNotReceiveWithAnyArgs().SaveChanges(default);
		await _snapshot.DidNotReceiveWithAnyArgs().CreateSnapshot(default!, default);
		await _storage.DidNotReceiveWithAnyArgs().UploadMaster(
			default!,
			default!,
			default);
	}

	[Test]
	public async Task SuccessPublishesOnlyAfterCommitAndCleansUpInOrder()
	{
		Assert.That((await Acknowledge()).IsSuccess, Is.True);
		Assert.That(_events, Is.EqualTo(SuccessEvents));
	}

	[Test]
	public async Task DatabaseOpenFailureStillCleansUp()
	{
		_factory.CreateMaster(MasterKey).Returns(_ => throw new IOException("Open failed."));
		_factory.CloseMaster(MasterKey).Returns(Task.CompletedTask);
		_events.Clear();
		Assert.ThrowsAsync<IOException>(() => Acknowledge());
		await _unit.DidNotReceiveWithAnyArgs().BeginTransaction(default);
		Assert.That(_events, Is.EqualTo(CleanupEvents.Skip(1)));
	}

	[System.Diagnostics.CodeAnalysis.SuppressMessage("Reliability", "CA2012", Justification = "Configures substitute ValueTask returns; no asynchronous operation starts here.")]
	private void RecordCleanup()
	{
		bool opened = false;
		_factory.CreateMaster(MasterKey).Returns(_ => { opened = true; return _unit; });
		_unit.CommitTransaction(Arg.Any<IUnitOfWorkTransaction>(), Arg.Any<CancellationToken>()).Returns(_ => Record("commit"));
		_unit.RollbackTransaction(Arg.Any<IUnitOfWorkTransaction>(), Arg.Any<CancellationToken>()).Returns(_ => Record("rollback"));
		_snapshot.CreateSnapshot(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(_ => Record("snapshot"));
		_storage.UploadMaster(
			MasterKey,
			Arg.Any<string>(),
			Arg.Any<CancellationToken>()).Returns(_ => Record("publish"));
		_factory.CloseMaster(MasterKey).Returns(_ => opened ? Record("database-close") : Task.CompletedTask);
		_storage.When(storage => storage.Close(Arg.Any<string>())).Do(_ => _events.Add("storage-dispose"));
		_access.DisposeAsync().Returns(_ => new ValueTask(Record("release")));
	}

	private Task Record(string value)
	{
		_events.Add(value);
		return Task.CompletedTask;
	}

	private async Task<AcknowledgeResponse> Acknowledge(CancellationToken cancellationToken = default)
	{
		using IServiceScope scope = _provider.CreateScope();
		return await scope.ServiceProvider.GetRequiredService<IMasterService>().Acknowledge(
			new AcknowledgeRequest { MasterDatasetKey = MasterKey, LocalDatasetKey = LocalKey, InstalledRevision = 5 }, cancellationToken);
	}
}
