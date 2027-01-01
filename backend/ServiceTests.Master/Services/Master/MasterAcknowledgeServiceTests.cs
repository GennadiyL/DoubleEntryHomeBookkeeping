using Exchange.Models.Databases;
using Business.Models.Exceptions;
using DataAccess.Core.Entities;
using Master.Contracts.Services.Synchronizations;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using NUnit.Framework;
using Shared.Contracts.Storage;

namespace ServiceTests.Master.Services.Master;

/// <summary>
/// Exercises acknowledgement through the complete registered Master service.
/// Repositories expose registration mutations independently of physical storage.
/// New acknowledgements publish only after the transaction commits.
/// Equal revisions renew activity while older acknowledgements leave it unchanged.
/// Future revisions and unknown copies are rejected before publication.
/// DAL failures request rollback and do not upload accepted state.
/// External storage and snapshot commands remain observable substitutes.
/// Database rollback semantics are verified separately with SQLite.
/// </summary>
[TestFixture(Category = "Local")]
public sealed class MasterAcknowledgeServiceTests : MasterServiceTestsBase
{
	[Test]
	public async Task RecordsInstalledRevisionAndPublishesAfterCommit()
	{
		Config.CurrentRevision = 7;
		bool committed = false;
		Unit.CommitTransaction(Arg.Any<IUnitOfWorkTransaction>(), Arg.Any<CancellationToken>()).
			Returns(_ => { committed = true; return Task.CompletedTask; });
		Snapshot.CreateSnapshot(MasterKey, Arg.Any<CancellationToken>()).Returns(_ =>
		{
			Assert.That(committed, Is.True);
			return Task.CompletedTask;
		});
		Assert.That((await Service.Acknowledge(Request(5))).IsSuccess, Is.True);
		Assert.That(Local.SyncRevision, Is.EqualTo(5));
		Assert.That(Local.SyncDateTime, Is.Not.Null);
		Unit.LocalRegistrationRepo.Received(1).Update(Local);
		await Unit.Received(1).CommitTransaction(Arg.Any<IUnitOfWorkTransaction>(), Arg.Any<CancellationToken>());
		await Snapshot.Received(1).CreateSnapshot(MasterKey, Arg.Any<CancellationToken>());
		await Storage.Received(1).Write(
			Arg.Any<string>(), Arg.Any<Stream>(), true, null, Arg.Any<CancellationToken>());
	}

	[Test]
	public async Task OlderAcknowledgementDoesNotPublish()
	{
		Config.CurrentRevision = 7;
		Local.SyncRevision = 5;
		DateTime previous = Tests.Common.Factories.SharedMockFactory.DateTimeService.UtcNow.AddDays(-1);
		Local.SyncDateTime = previous;
		Assert.That((await Service.Acknowledge(Request(3))).IsSuccess, Is.True);
		Assert.That(Local.SyncRevision, Is.EqualTo(5));
		Assert.That(Local.SyncDateTime, Is.EqualTo(previous));
		Unit.LocalRegistrationRepo.DidNotReceiveWithAnyArgs().Update(default!);
		await Storage.DidNotReceiveWithAnyArgs().Write(default!, default!, default, default, default);
	}

	[Test]
	public async Task InitialRevisionZeroIsAcknowledged()
	{
		Assert.That((await Service.Acknowledge(Request(0))).IsSuccess, Is.True);
		Assert.That(Local.SyncDateTime, Is.Not.Null);
		Unit.LocalRegistrationRepo.Received(1).Update(Local);
	}

	[Test]
	public async Task RepeatedAcknowledgementRefreshesActivityWithoutChangingRevision()
	{
		DateTime now = Tests.Common.Factories.SharedMockFactory.DateTimeService.UtcNow;
		Config.CurrentRevision = Local.SyncRevision = 5;
		Local.SyncDateTime = now.AddDays(-1);
		Assert.That((await Service.Acknowledge(Request(5))).IsSuccess, Is.True);
		Assert.That(Local.SyncDateTime, Is.EqualTo(now));
		Assert.That(Local.SyncRevision, Is.EqualTo(5));
		await Snapshot.Received(1).CreateSnapshot(MasterKey, Arg.Any<CancellationToken>());
	}

	[TestCase(-1)]
	[TestCase(1)]
	public async Task InvalidRevisionDoesNotPublish(long revision)
	{
		Assert.ThrowsAsync<InvalidSyncBatchException>(() => Service.Acknowledge(Request(revision)));
		await Storage.DidNotReceiveWithAnyArgs().Write(default!, default!, default, default, default);
	}

	[Test]
	public async Task SaveFailureRollsBackWithoutPublication()
	{
		Unit.SaveChanges(Arg.Any<CancellationToken>()).Returns(Task.CompletedTask, Task.FromException(new IOException("Save failed")));
		Assert.ThrowsAsync<IOException>(() => Service.Acknowledge(Request(0)));
		await Unit.Received(1).RollbackTransaction(Arg.Any<IUnitOfWorkTransaction>(), CancellationToken.None);
		await Storage.DidNotReceiveWithAnyArgs().Write(default!, default!, default, default, default);
		await Factory.Received(1).CloseMaster(MasterKey);
	}

	[Test]
	public async Task CancelledOwnerWaitDoesNotReadStorage()
	{
		using CancellationTokenSource caller = new();
		TaskCompletionSource<IStorageLock> waiting = new(TaskCreationOptions.RunContinuationsAsynchronously);
		Locks.AcquireNamed(OwnerLock, caller.Token).Returns(waiting.Task.WaitAsync(caller.Token));
		Task<AcknowledgeResponse> pending = Service.Acknowledge(Request(0), caller.Token);
		Assert.That(pending.IsCompleted, Is.False);
		caller.Cancel();
		Assert.CatchAsync<OperationCanceledException>(() => pending);
		await Storage.DidNotReceiveWithAnyArgs().Read(default!, default!, default, default);
	}

	[Test]
	public async Task PreCancelledDoesNotAcquireStorage()
	{
		Assert.CatchAsync<OperationCanceledException>(() => Service.Acknowledge(Request(0), new CancellationToken(true)));
		await Locks.DidNotReceiveWithAnyArgs().AcquireNamed(default!, default);
	}

	[Test]
	public void MissingRegistrationReportsRemoval()
	{
		Unit.LocalRegistrationRepo.GetByLocalDatasetKey(LocalKey, Arg.Any<CancellationToken>())
			.Returns((Business.Models.Entities.Synchronizations.LocalRegistration?)null);
		Unit.LocalRegistrationRepo.GetAll(Arg.Any<CancellationToken>()).Returns(Array.Empty<Business.Models.Entities.Synchronizations.LocalRegistration>());
		MasterOperationException? error = Assert.ThrowsAsync<MasterOperationException>(() => Service.Acknowledge(Request(0)));
		Assert.That(error!.Failure, Is.EqualTo(MasterFailure.RegistrationRemoved));
	}

	private static AcknowledgeRequest Request(long revision) => new()
		{ MasterDatasetKey = MasterKey, LocalDatasetKey = LocalKey, InstalledRevision = revision };

	[Test]
	public async Task InvalidDatasetCannotBeAcknowledged()
	{
		Config.MasterDatasetKey = "other";
		Assert.ThrowsAsync<InvalidSyncBatchException>(() => Service.Acknowledge(Request(0)));
		await Unit.DidNotReceiveWithAnyArgs().RollbackTransaction(Arg.Any<IUnitOfWorkTransaction>(), CancellationToken.None);
		await Storage.DidNotReceiveWithAnyArgs().Write(default!, default!, default, default, default);
	}
}
