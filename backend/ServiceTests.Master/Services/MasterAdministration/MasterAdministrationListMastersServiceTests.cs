using Business.Models.Entities.Administration;
using Business.Models.Enums;
using Exchange.Models.Setups;
using NSubstitute;
using NUnit.Framework;
using ServiceTests.Master.Services.Master;
using Tests.Common.Factories;
using MasterEntity = Business.Models.Entities.Administration.Master;

namespace ServiceTests.Master.Services.MasterAdministration;

/// <summary>
/// Verifies discovery and expiry through ListMasters.
/// Only owner-visible public states may leave the registry.
/// An account with no publications does not need a new Owner row.
/// The production administration service resolves the authenticated Owner and its lock.
/// Substituted registry repositories isolate publication state and ownership.
/// Storage and dataset calls remain observable without external resources.
/// The fixture resets the Owner, database and lease before each invocation.
/// </summary>
[TestFixture(Category = "Local")]
public sealed class MasterAdministrationListMastersServiceTests : MasterServiceTestsBase
{
	[Test]
	public async Task MissingOwnerReturnsAnEmptyListWithoutCreatingAnAccount()
	{
		Registry.OwnerRepo.GetByOwnerKey(OwnerKey, Arg.Any<CancellationToken>()).Returns((Owner?)null);
		Assert.That(await Administration.ListMasters(), Is.Empty);
		Registry.OwnerRepo.DidNotReceiveWithAnyArgs().Add(default!);
		await Locks.Received(1).Acquire(OwnerLock, Arg.Any<CancellationToken>());
		await Lease.Received(1).DisposeAsync();
	}

	[Test]
	public async Task ListReturnsPublicStateAndSkipsPrivateStagingRows()
	{
		Registry.MasterRepo.GetByOwner(
			Owner.Id,
			MasterState.Active,
			Arg.Any<CancellationToken>()).Returns(new[] { Publication });
		MasterPublicInfo row = (await Administration.ListMasters()).Single();
		Assert.That(row.MasterDatasetKey, Is.EqualTo(MasterKey));
		Assert.That(row.State, Is.EqualTo(MasterPublicState.Active));
		await Registry.MasterRepo.DidNotReceive().GetByOwner(
			Owner.Id,
			MasterState.New,
			Arg.Any<CancellationToken>());
	}

	[TestCase(true)]
	[TestCase(false)]
	public async Task ExpiryReclaimsStorageOnlyAfterConditionalUpdate(bool expired)
	{
		DateTime cutoff = SharedMockFactory.DateTimeService.UtcNow.AddDays(-3);
		Publication.State = MasterState.Created;
		Publication.LastOriginatorContact = cutoff;
		Registry.MasterRepo.GetByOwner(
			Owner.Id,
			MasterState.Created,
			Arg.Any<CancellationToken>()).Returns(new[] { Publication }, Array.Empty<MasterEntity>());
		Registry.MasterRepo.ExpireIfCreated(
			Owner.Id,
			Publication.Id,
			cutoff,
			Arg.Any<CancellationToken>()).Returns(expired);
		Assert.That(await Administration.ListMasters(), Is.Empty);
		await Storage.Received(expired ? 1 : 0).Delete(
			$"Master_{MasterKey}/master.db",
			null,
			Arg.Any<CancellationToken>());
		await Registry.MasterRepo.Received(expired ? 1 : 0).MarkPurgedIfExpired(
			Owner.Id,
			Publication.Id,
			Arg.Any<CancellationToken>());
	}

	[Test]
	public async Task FailedSnapshotListingLeavesExpiredPublicationForRetry()
	{
		Publication.State = MasterState.Expired;
		Registry.MasterRepo.GetByOwner(
			Owner.Id,
			MasterState.Expired,
			Arg.Any<CancellationToken>()).Returns(new[] { Publication });
		Storage.List(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(
			Task.FromException<IReadOnlyList<string>>(new IOException()),
			Task.FromResult<IReadOnlyList<string>>([]));

		Assert.That(await Administration.ListMasters(), Is.Empty);
		await Registry.MasterRepo.DidNotReceiveWithAnyArgs().MarkPurgedIfExpired(default, default, default);
		await Storage.DidNotReceiveWithAnyArgs().Delete(default!, default, default);

		Assert.That(await Administration.ListMasters(), Is.Empty);
		await Registry.MasterRepo.Received(1).MarkPurgedIfExpired(
			Owner.Id,
			Publication.Id,
			Arg.Any<CancellationToken>());
	}
}
