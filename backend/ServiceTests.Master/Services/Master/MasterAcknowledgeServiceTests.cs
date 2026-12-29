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
/// Repeated and older acknowledgements preserve the recorded revision and time.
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
		Snapshot.CreateSnapshot("master", Arg.Any<CancellationToken>()).Returns(_ =>
		{
			Assert.That(committed, Is.True);
			return Task.CompletedTask;
		});
		Assert.That((await Service.Acknowledge(Request(5))).IsSuccess, Is.True);
		Assert.That(Local.SyncRevision, Is.EqualTo(5));
		Assert.That(Local.SyncDateTime, Is.Not.Null);
		Unit.LocalRegistrationRepo.Received(1).Update(Local);
		await Unit.Received(1).CommitTransaction(Arg.Any<IUnitOfWorkTransaction>(), Arg.Any<CancellationToken>());
		await Snapshot.Received(1).CreateSnapshot("master", Arg.Any<CancellationToken>());
		await Storage.Received(1).Write(
			Arg.Any<string>(), Arg.Any<Stream>(), true, Arg.Any<IStorageLock>(), Arg.Any<CancellationToken>());
	}

	[TestCase(3)]
	[TestCase(5)]
	public async Task OlderAndRepeatedAcknowledgementsDoNotPublish(long revision)
	{
		Config.CurrentRevision = 7;
		Local.SyncRevision = 5;
		DateTime previous = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc);
		Local.SyncDateTime = previous;
		Assert.That((await Service.Acknowledge(Request(revision))).IsSuccess, Is.True);
		Assert.That(Local.SyncRevision, Is.EqualTo(5));
		Assert.That(Local.SyncDateTime, Is.EqualTo(previous));
		await Unit.DidNotReceiveWithAnyArgs().SaveChanges(default);
		await Storage.DidNotReceiveWithAnyArgs().Write(default!, default!, default, default, default);
	}

	[Test]
	public async Task InitialRevisionZeroIsAcknowledged()
	{
		Assert.That((await Service.Acknowledge(Request(0))).IsSuccess, Is.True);
		Assert.That(Local.SyncDateTime, Is.Not.Null);
		await Unit.Received(1).SaveChanges(Arg.Any<CancellationToken>());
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
		Unit.SaveChanges(Arg.Any<CancellationToken>()).ThrowsAsync(new IOException("Save failed"));
		Assert.ThrowsAsync<IOException>(() => Service.Acknowledge(Request(0)));
		await Unit.Received(1).RollbackTransaction(Arg.Any<IUnitOfWorkTransaction>(), CancellationToken.None);
		await Storage.DidNotReceiveWithAnyArgs().Write(default!, default!, default, default, default);
		await Factory.Received(1).CloseMaster("master");
	}

	[Test]
	public async Task BusyMasterDoesNotReadStorage()
	{
		Locks.TryAcquire(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns((IStorageLock?)null);
		Assert.ThrowsAsync<MasterBusyException>(() => Service.Acknowledge(Request(0)));
		await Storage.DidNotReceiveWithAnyArgs().Read(default!, default!, default, default);
	}

	[Test]
	public async Task PreCancelledDoesNotAcquireStorage()
	{
		Assert.CatchAsync<OperationCanceledException>(() => Service.Acknowledge(Request(0), new CancellationToken(true)));
		await Locks.DidNotReceiveWithAnyArgs().TryAcquire(default!, default);
	}

	private static AcknowledgeRequest Request(long revision) => new()
		{ MasterDatasetKey = "master", LocalDatasetKey = "local", InstalledRevision = revision };

	[TestCase("identity")]
	[TestCase("registration")]
	public async Task InvalidDatasetCannotBeAcknowledged(string invalid)
	{
		if (invalid == "identity") { Config.MasterDatasetKey = "other"; }
		else { Unit.LocalRegistrationRepo.GetByLocalDatasetKey("local", Arg.Any<CancellationToken>()).
			Returns((Business.Models.Entities.Synchronizations.LocalRegistration?)null); }
		Assert.ThrowsAsync<InvalidSyncBatchException>(() => Service.Acknowledge(Request(0)));
		await Unit.Received(1).RollbackTransaction(Arg.Any<IUnitOfWorkTransaction>(), CancellationToken.None);
		await Storage.DidNotReceiveWithAnyArgs().Write(default!, default!, default, default, default);
	}
}
