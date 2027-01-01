using Exchange.Models.Databases;
using NSubstitute;
using NUnit.Framework;
using Synchronization.Contracts.Adapters.Master;

namespace ServiceTests.Synchronization.Services.LocalSetup;

/// <summary>
/// Checks publication from a standalone Local.
/// Replacement must retain the originator's edit timestamp.
/// Acknowledgement follows installation of revision zero.
/// An existing link prevents another publication.
/// </summary>
[TestFixture(Category = "Local")]
public sealed class LocalSetupCreateMasterServiceTests : LocalSetupServiceTestsBase
{
	[Test]
	public async Task PublishesLocalAndInstallsRevisionZeroBeforeAcknowledging()
	{
		Remote.CreateMaster(
			OwnerKey,
			Arg.Is<CreateMasterParam>(param => param.LocalDatasetKey == LocalKey),
			Arg.Any<CancellationToken>()).Returns(MasterKey);
		await Service.CreateMaster(LocalKey, OwnerKey);
		Received.InOrder(() =>
		{
			Install.InstallAfterPublication(
				LocalKey,
				Configuration.LastLocalEdit,
				Arg.Any<CancellationToken>());
			Remote.Acknowledge(
				OwnerKey,
				Arg.Is<AcknowledgeRequest>(request => request.LocalDatasetKey == LocalKey &&
					request.MasterDatasetKey == MasterKey && request.InstalledRevision == 0),
				Arg.Any<CancellationToken>());
		});
	}

	[Test]
	public async Task LinkedLocalCannotBePublishedAgain()
	{
		LinkLocal();
		Assert.ThrowsAsync<InvalidOperationException>(() => Service.CreateMaster(LocalKey, OwnerKey));
		await Remote.DidNotReceiveWithAnyArgs().CreateMaster(
			default!,
			default!,
			default);
	}
}
