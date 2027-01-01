using Business.Models.Entities.Synchronizations;
using Business.Models.Enums;
using Business.Models.Exceptions;
using Exchange.Models.Databases;
using NSubstitute;
using NUnit.Framework;
using ServiceTests.Master.Services.Master;

namespace ServiceTests.Master.Services.MasterAdministration;

/// <summary>
/// Verifies the minimum revision and registration identity returned to a new client.
/// Retries must recognize an existing Local before publishing another snapshot.
/// An incompatible database must remain unchanged.
/// The production administration service resolves the authenticated Owner and its lock.
/// Substituted registry repositories isolate publication state and ownership.
/// Storage and dataset calls remain observable without external resources.
/// The fixture resets the Owner, database and lease before each invocation.
/// </summary>
[TestFixture(Category = "Local")]
public sealed class MasterAdministrationRegisterLocalServiceTests : MasterServiceTestsBase
{
	[Test]
	public async Task NewRegistrationPublishesOnceAndRetryReturnsTheSameMinimumRevision()
	{
		Config.CurrentRevision = 7;
		Unit.LocalRegistrationRepo.GetByLocalDatasetKey(LocalKey, Arg.Any<CancellationToken>())
			.Returns((LocalRegistration?)null, Local);
		Assert.That(await Administration.RegisterLocal(MasterKey, LocalKey), Is.EqualTo(7));
		Assert.That(await Administration.RegisterLocal(MasterKey, LocalKey), Is.EqualTo(7));
		Unit.LocalRegistrationRepo.Received(1).Add(Arg.Is<LocalRegistration>(row => row.LocalDatasetKey == LocalKey));
		await Snapshot.Received(1).CreateSnapshot(MasterKey, Arg.Any<CancellationToken>());
	}

	[Test]
	public void PendingPublicationRejectsNewAttachments()
	{
		Publication.State = MasterState.Created;
		MasterOperationException? error = Assert.ThrowsAsync<MasterOperationException>(() => Administration.RegisterLocal(MasterKey, LocalKey));
		Assert.That(error!.Failure, Is.EqualTo(MasterFailure.MasterNotActive));
		Factory.DidNotReceiveWithAnyArgs().CreateMaster(default!);
	}

	[Test]
	public async Task IncompatibleMasterRejectsRegistrationBeforeMutation()
	{
		Unit.GetSchemaVersion(Arg.Any<CancellationToken>()).Returns(999);
		Unit.LocalRegistrationRepo.GetByLocalDatasetKey(LocalKey, Arg.Any<CancellationToken>()).Returns((LocalRegistration?)null);
		IncompatibleSchemaException? error = Assert.ThrowsAsync<IncompatibleSchemaException>(() => Administration.RegisterLocal(MasterKey, LocalKey));
		Assert.That(error!.ActualVersion, Is.EqualTo(999));
		Unit.LocalRegistrationRepo.DidNotReceiveWithAnyArgs().Add(default!);
		await Unit.DidNotReceiveWithAnyArgs().SaveChanges(default);
		await Snapshot.DidNotReceiveWithAnyArgs().CreateSnapshot(default!, default);
		await Factory.Received(1).CloseMaster(MasterKey);
		await Lease.Received(1).DisposeAsync();
	}
}
