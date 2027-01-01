using Business.Models.Entities.Administration;
using DataAccess.Core.Entities;
using Exchange.Models.Databases;
using NSubstitute;
using NUnit.Framework;
using ServiceTests.Master.Services.Master;

namespace ServiceTests.Master.Services.MasterAdministration;

/// <summary>
/// Checks deletion evidence and storage reclamation across retries.
/// A failed registry transition must leave all files in place.
/// A confirmed deletion allows safe repeated cleanup.
/// The production administration service resolves the authenticated Owner and its lock.
/// Substituted registry repositories isolate publication state and ownership.
/// Storage and dataset calls remain observable without external resources.
/// The fixture resets the Owner, database and lease before each invocation.
/// </summary>
[TestFixture(Category = "Local")]
public sealed class MasterAdministrationDeleteMasterServiceTests : MasterServiceTestsBase
{
	[Test]
	public async Task RepeatedDeletionRetainsOneOwnerScopedTombstoneAndRetriesCleanup()
	{
		Registry.MasterRepo.Delete(
			Owner.Id,
			Publication.Id,
			Arg.Any<CancellationToken>()).Returns(true);
		Registry.DeletedMasterRepo.Exists(
			Owner.Id,
			Publication.Id,
			Arg.Any<CancellationToken>()).Returns(false, true);
		await Administration.DeleteMaster(MasterKey);
		await Administration.DeleteMaster(MasterKey);
		Registry.DeletedMasterRepo.Received(1).Add(Arg.Is<DeletedMaster>(row => row.OwnerId == Owner.Id && row.Id == Publication.Id));
		await Registry.Received(1).CommitTransaction(Arg.Any<IUnitOfWorkTransaction>(), Arg.Any<CancellationToken>());
		await Storage.Received(2).Delete(
			$"Master_{MasterKey}/master.db",
			null,
			Arg.Any<CancellationToken>());
	}

	[Test]
	public async Task FailedConditionalDeleteDoesNotCreateEvidenceOrReclaimFiles()
	{
		MasterOperationException? error = Assert.ThrowsAsync<MasterOperationException>(() => Administration.DeleteMaster(MasterKey));
		Assert.That(error!.Failure, Is.EqualTo(MasterFailure.MasterUnavailable));
		Registry.DeletedMasterRepo.DidNotReceiveWithAnyArgs().Add(default!);
		await Storage.DidNotReceiveWithAnyArgs().Delete(
			default!,
			default,
			default);
	}
}
