using Business.Models.Entities.Config;
using Business.Models.Entities.Synchronizations;
using Business.Models.Enums;
using Exchange.Models.Databases;
using NSubstitute;
using NUnit.Framework;
using ServiceTests.Master.Services.Master;
using Tests.Common.Factories;

namespace ServiceTests.Master.Services.MasterAdministration;

/// <summary>
/// Exercises publication of a standalone backup through CreateMaster.
/// Tests distinguish an identical retry from a stale upload by the last Local edit.
/// The caller retains ownership of its stream while the service closes the working copy.
/// The production administration service resolves the authenticated Owner and its lock.
/// Substituted registry repositories isolate publication state and ownership.
/// Storage and dataset calls remain observable without external resources.
/// The fixture resets the Owner, database and lease before each invocation.
/// </summary>
[TestFixture(Category = "Local")]
public sealed class MasterAdministrationCreateMasterServiceTests : MasterServiceTestsBase
{
	private readonly DateTime _edit = SharedMockFactory.DateTimeService.UtcNow.AddDays(-1);

	private void PrepareStandalone()
	{
		Config.MasterDatasetKey = null;
		Config.OwnerKey = null;
		Factory.CreateMaster(Arg.Any<string>()).Returns(call =>
		{
			Unit.MasterDatasetKey.Returns(call.Arg<string>());
			return Unit;
		});
		LocalConfig local = new() { LocalDatasetKey = LocalKey, LastLocalEdit = _edit };
		Unit.LocalConfigRepo.GetAll(Arg.Any<CancellationToken>()).Returns(new[] { local });
	}

	[Test]
	public async Task PublicationUsesTheOwnerAndRegistersTheOriginatorAtRevisionZero()
	{
		PrepareStandalone();
		Registry.MasterRepo.Publish(
			Owner.Id,
			Arg.Any<Guid>(),
			Arg.Any<DateTime>(),
			Arg.Any<CancellationToken>()).Returns(true);
		using MemoryStream upload = new([1, 2, 3]);
		string key = await Administration.CreateMaster(new CreateMasterParam { Snapshot = upload, LocalDatasetKey = LocalKey });
		Assert.That(upload.CanRead, Is.True);
		Assert.That(Config.OwnerKey, Is.EqualTo(OwnerKey));
		Assert.That(Config.MasterDatasetKey, Is.EqualTo(key));
		Assert.That(Config.CurrentRevision, Is.Zero);
		Unit.LocalRegistrationRepo.Received(1).Add(Arg.Is<LocalRegistration>(row => row.LocalDatasetKey == LocalKey && row.SyncDateTime == null));
		await Snapshot.Received(1).CreateSnapshot(key, Arg.Any<CancellationToken>());
		await Factory.Received(1).CloseMaster(key);
	}

	[TestCase(false)]
	[TestCase(true)]
	public async Task RetryRecognizesSameEditAndRejectsAnOlderBackup(bool stale)
	{
		PrepareStandalone();
		Publication.State = MasterState.Created;
		Publication.LastOriginatorEdit = stale ? _edit.AddMinutes(1) : _edit;
		Registry.MasterRepo.GetByOriginator(
			Owner.Id,
			LocalKey,
			MasterState.Created,
			Arg.Any<CancellationToken>()).Returns(new[] { Publication });
		using MemoryStream upload = new([1]);
		CreateMasterParam input = new() { Snapshot = upload, LocalDatasetKey = LocalKey };
		if (stale)
		{
			MasterOperationException? error = Assert.ThrowsAsync<MasterOperationException>(() => Administration.CreateMaster(input));
			Assert.That(error!.Failure, Is.EqualTo(MasterFailure.StaleCreation));
		}
		else
		{
			Assert.That(await Administration.CreateMaster(input), Is.EqualTo(MasterKey));
		}
		Registry.MasterRepo.DidNotReceiveWithAnyArgs().Add(default!);
		await Snapshot.DidNotReceiveWithAnyArgs().CreateSnapshot(default!, default);
	}
}
