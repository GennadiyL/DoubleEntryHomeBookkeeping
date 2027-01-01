using Business.Models.Entities.Synchronizations;
using Business.Models.Exceptions;
using Exchange.Models.Databases;
using NSubstitute;
using NUnit.Framework;
using ServiceTests.Master.Services.Master;

namespace ServiceTests.Master.Services.MasterAdministration;

/// <summary>
/// Covers removal of the caller's former Local registration.
/// A repeated disconnect notice must not republish unchanged metadata.
/// The database owner must agree with the registry.
/// The production administration service resolves the authenticated Owner and its lock.
/// Substituted registry repositories isolate publication state and ownership.
/// Storage and dataset calls remain observable without external resources.
/// The fixture resets the Owner, database and lease before each invocation.
/// </summary>
[TestFixture(Category = "Local")]
public sealed class MasterAdministrationUnregisterLocalServiceTests : MasterServiceTestsBase
{
	[Test]
	public async Task RepeatedNoticeRemovesAndPublishesOnlyOnce()
	{
		Unit.LocalRegistrationRepo.GetByLocalDatasetKey(LocalKey, Arg.Any<CancellationToken>())
			.Returns(Local, (LocalRegistration?)null);
		await Administration.UnregisterLocal(MasterKey, LocalKey);
		await Administration.UnregisterLocal(MasterKey, LocalKey);
		Unit.LocalRegistrationRepo.Received(1).Remove(Local);
		await Snapshot.Received(1).CreateSnapshot(MasterKey, Arg.Any<CancellationToken>());
		await Factory.Received(2).CloseMaster(MasterKey);
	}

	[Test]
	public async Task IncompatibleMasterRetainsExistingRegistration()
	{
		Unit.GetSchemaVersion(Arg.Any<CancellationToken>()).Returns(999);
		Assert.ThrowsAsync<IncompatibleSchemaException>(() => Administration.UnregisterLocal(MasterKey, LocalKey));
		Unit.LocalRegistrationRepo.DidNotReceiveWithAnyArgs().Remove(default!);
		await Unit.DidNotReceiveWithAnyArgs().SaveChanges(default);
		await Snapshot.DidNotReceiveWithAnyArgs().CreateSnapshot(default!, default);
		await Factory.Received(1).CloseMaster(MasterKey);
		await Lease.Received(1).DisposeAsync();
	}

	[Test]
	public void ForeignOwnerCannotRemoveRegistration()
	{
		Config.OwnerKey = Guid.NewGuid().ToString();
		MasterOperationException? error = Assert.ThrowsAsync<MasterOperationException>(() => Administration.UnregisterLocal(MasterKey, LocalKey));
		Assert.That(error!.Failure, Is.EqualTo(MasterFailure.MasterUnavailable));
		Unit.LocalRegistrationRepo.DidNotReceiveWithAnyArgs().Remove(default!);
	}
}
