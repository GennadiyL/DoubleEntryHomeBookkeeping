using NSubstitute;
using NSubstitute.ExceptionExtensions;
using NUnit.Framework;

namespace ServiceTests.Synchronization.Services.LocalSetup;

/// <summary>
/// Checks that Master deletion is confirmed before detachment.
/// A failed request keeps the existing Local link intact.
/// </summary>
[TestFixture(Category = "Local")]
public sealed class LocalSetupDeleteMasterServiceTests : LocalSetupServiceTestsBase
{
	[Test]
	public async Task ConfirmedDeletionDetachesMatchingLocal()
	{
		LinkLocal();
		await Service.DeleteMaster(OwnerKey, MasterKey);
		Received.InOrder(() =>
		{
			Remote.DeleteMaster(
				OwnerKey,
				MasterKey,
				Arg.Any<CancellationToken>());
			Reset.Reset(Local, CancellationToken.None);
		});
		Assert.That(Current.MasterDatasetKey, Is.Null);
		Assert.That(Current.OwnerKey, Is.Null);
		Assert.That(Current.CurrentRevision, Is.Zero);
	}

	[Test]
	public async Task FailedRemoteDeletionPreservesLink()
	{
		LinkLocal();
		Remote.DeleteMaster(
			OwnerKey,
			MasterKey,
			Arg.Any<CancellationToken>()).ThrowsAsync(new IOException());
		Assert.ThrowsAsync<IOException>(() => Service.DeleteMaster(OwnerKey, MasterKey));
		Assert.That(Current.MasterDatasetKey, Is.EqualTo(MasterKey));
		await Reset.DidNotReceiveWithAnyArgs().Reset(default!, default);
	}
}
