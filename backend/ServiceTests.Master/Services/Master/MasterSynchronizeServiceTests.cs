using System.Text.Json;
using Business.Models.Constants;
using Business.Models.Entities;
using Business.Models.Exceptions;
using DataAccess.Core.Entities;
using Exchange.Models.Enums;
using Exchange.Models.Synchronizations;
using Master.Contracts.Services.Synchronizations;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using NUnit.Framework;
using Shared.Contracts.Storage;

namespace ServiceTests.Master.Services.Master;

/// <summary>
/// Exercises public synchronization with the complete Master business pipeline.
/// Actual merge operations map and validate incoming catalog changes.
/// DAL substitutes expose persisted entities, receipts and transaction decisions.
/// Retries verify payload identity rather than merely repeating mock responses.
/// Storage substitutes observe publication after successful business persistence.
/// Invalid contracts and unregistered copies must not publish accepted revisions.
/// Failure paths verify rollback requests without pretending to implement a database.
/// Physical rollback and snapshot atomicity remain covered by SQLite tests.
/// </summary>
[TestFixture(Category = "Local")]
public sealed class MasterSynchronizeServiceTests : MasterServiceTestsBase
{
	[Test]
	public async Task NewCategoryRunsMergeAndPublishesReceiptWithoutAcknowledging()
	{
		SynchronizeRequest request = Request();
		Guid id = Guid.NewGuid();
		SyncObject item = new() { Id = id, Type = nameof(Category), EditRevision = null, ModificationType = ModificationType.None };
		item.Properties.Add(nameof(Category.Name), JsonSerializer.SerializeToElement("Food"));
		item.Properties.Add(nameof(Category.Description), JsonSerializer.SerializeToElement((string?)null));
		item.Properties.Add(nameof(Category.IsFavorite), JsonSerializer.SerializeToElement(false));
		item.Properties.Add(nameof(Category.GroupId), JsonSerializer.SerializeToElement(RootsIds.CategoryGroupId));
		item.Properties.Add(nameof(Category.Order), JsonSerializer.SerializeToElement(0));
		request.Container.Batches[0].Added.Add(item);
		Assert.That((await Service.Synchronize(request)).Revision, Is.EqualTo(1));
		Unit.CategoryRepo.Received(1).Add(Arg.Is<Category>(category => category.Id == id && category.Name == "Food" && category.EditRevision == 1));
		Assert.That(Receipts.Single().SyncKey, Is.EqualTo("batch"));
		Assert.That(Receipts.Single().PayloadHash, Is.Not.Empty);
		Assert.That(Local.SyncDateTime, Is.Null);
		await Unit.Received(1).CommitTransaction(Arg.Any<IUnitOfWorkTransaction>(), Arg.Any<CancellationToken>());
		await Storage.Received(2).Write(Arg.Any<string>(), Arg.Any<Stream>(), true, Arg.Any<IStorageLock?>(), Arg.Any<CancellationToken>());
	}

	[Test]
	public async Task IdenticalRetryDoesNotAllocateOrPublishAgain()
	{
		SynchronizeRequest request = Request();
		await Service.Synchronize(request);
		Storage.ClearReceivedCalls();
		Assert.That((await Service.Synchronize(request)).Revision, Is.EqualTo(1));
		Assert.That(Receipts, Has.Count.EqualTo(1));
		await Storage.DidNotReceiveWithAnyArgs().Write(default!, default!, default, default, default);
	}

	[Test]
	public async Task ChangedPayloadUnderExistingKeyIsRejected()
	{
		SynchronizeRequest request = Request();
		await Service.Synchronize(request);
		request.Container.Batches[0].CreatedAt = request.Container.Batches[0].CreatedAt.AddSeconds(1);
		Assert.ThrowsAsync<InvalidSyncBatchException>(() => Service.Synchronize(request));
		Assert.That(Receipts, Has.Count.EqualTo(1));
		await Unit.Received(1).RollbackTransaction(Arg.Any<IUnitOfWorkTransaction>(), CancellationToken.None);
	}

	[TestCase("format")]
	[TestCase("schema")]
	[TestCase("master")]
	[TestCase("local")]
	public async Task InvalidEnvelopeDoesNotAcquireStorage(string field)
	{
		SynchronizeRequest request = Request();
		if (field == "format") { request.Container.FormatVersion = -1; }
		if (field == "schema") { request.Container.SchemaVersion = -1; }
		if (field == "master") { request.Container.MasterDatasetKey = ""; }
		if (field == "local") { request.Container.LocalDatasetKey = ""; }
		Assert.ThrowsAsync<InvalidSyncBatchException>(() => Service.Synchronize(request));
		await Locks.DidNotReceiveWithAnyArgs().AcquireNamed(default!, default);
	}

	[Test]
	public async Task InvalidBatchRollsBackWithoutPublication()
	{
		SynchronizeRequest request = Request();
		request.Container.Batches[0].Priority = (ConflictPriority)99;
		Assert.ThrowsAsync<InvalidSyncBatchException>(() => Service.Synchronize(request));
		await Unit.Received(1).RollbackTransaction(Arg.Any<IUnitOfWorkTransaction>(), CancellationToken.None);
		await Storage.DidNotReceiveWithAnyArgs().Write(default!, default!, default, default, default);
	}

	[Test]
	public async Task SaveFailureRollsBackAndClosesMaster()
	{
		Unit.SaveChanges(Arg.Any<CancellationToken>()).Returns(Task.CompletedTask, Task.FromException(new IOException("Save failed")));
		Assert.ThrowsAsync<IOException>(() => Service.Synchronize(Request()));
		await Unit.Received(1).RollbackTransaction(Arg.Any<IUnitOfWorkTransaction>(), CancellationToken.None);
		await Factory.Received(1).CloseMaster(MasterKey);
		await Storage.DidNotReceiveWithAnyArgs().Write(default!, default!, default, default, default);
	}

	[Test]
	public async Task PreCancelledDoesNotAcquireStorage()
	{
		Assert.CatchAsync<OperationCanceledException>(() => Service.Synchronize(Request(), new CancellationToken(true)));
		await Locks.DidNotReceiveWithAnyArgs().AcquireNamed(default!, default);
	}

	private static SynchronizeRequest Request()
	{
		SyncContainer container = new() { FormatVersion = SyncContainer.CurrentFormatVersion, MasterDatasetKey = MasterKey, LocalDatasetKey = LocalKey, SchemaVersion = 1 };
		container.Batches.Add(new SyncBatch { SyncKey = "batch", CreatedAt = new DateTime(2026, 12, 9, 0, 0, 0, DateTimeKind.Utc), Priority = ConflictPriority.Local });
		return new SynchronizeRequest { Container = container };
	}
}
