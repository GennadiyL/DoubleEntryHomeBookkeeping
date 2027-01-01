using NSubstitute;
using NUnit.Framework;
using Synchronization.Contracts.Adapters.Master;

namespace ServiceTests.Synchronization.Services.LocalSetup;

/// <summary>
/// Checks connecting a new Local and reusing an existing link.
/// Registration supplies a minimum download revision.
/// Acknowledgement must use the installed revision.
/// A publication from another Owner is rejected.
/// </summary>
[TestFixture(Category = "Local")]
public sealed class LocalSetupConnectLocalServiceTests : LocalSetupServiceTestsBase
{
	[Test]
	public async Task InaccessibleLocalCannotBeMistakenForAnAbsentLink()
	{
		LinkLocal();
		Local.GetSchemaVersion(Arg.Any<CancellationToken>()).Returns(Task.FromException<int>(new IOException()));
		Assert.ThrowsAsync<IOException>(() => Service.ConnectLocal(
			OwnerKey,
			MasterKey,
			"Second"));
		await Remote.DidNotReceiveWithAnyArgs().RegisterLocal(
			default!,
			default!,
			default!,
			default);
	}

	[Test]
	public async Task ExistingLinkReusesLocalWithoutRegisteringAgain()
	{
		LinkLocal();
		string key = await Service.ConnectLocal(
			OwnerKey,
			MasterKey,
			"Second");
		Assert.That(key, Is.EqualTo(LocalKey));
		await Remote.DidNotReceiveWithAnyArgs().RegisterLocal(
			default!,
			default!,
			default!,
			default);
	}

	[Test]
	public async Task NewLocalDownloadsAtLeastRegisteredRevisionAndAcknowledgesInstalledRevision()
	{
		Downloaded.CurrentRevision = 5;
		Remote.RegisterLocal(
			OwnerKey,
			MasterKey,
			Arg.Any<string>(),
			Arg.Any<CancellationToken>()).Returns(4L);
		string key = await Service.ConnectLocal(
			OwnerKey,
			MasterKey,
			"Second");
		Assert.That(key, Is.Not.EqualTo(LocalKey));
		await Remote.Received(1).Download(
			OwnerKey,
			Arg.Is<DownloadRequest>(request => request.MinimumRevision == 4 && request.LocalDatasetKey == key),
			Arg.Any<CancellationToken>());
		await Install.Received(1).InstallNewLocal(key, Arg.Any<CancellationToken>());
		await Remote.Received(1).Acknowledge(
			OwnerKey,
			Arg.Is<AcknowledgeRequest>(request => request.LocalDatasetKey == key && request.InstalledRevision == 5),
			Arg.Any<CancellationToken>());
	}

	[Test]
	public async Task ForeignPublicationCannotBeInstalledOrAcknowledged()
	{
		Downloaded.OwnerKey = Guid.NewGuid().ToString();
		Assert.ThrowsAsync<InvalidDataException>(() => Service.ConnectLocal(
			OwnerKey,
			MasterKey,
			"Second"));
		await Install.DidNotReceiveWithAnyArgs().InstallNewLocal(default!, default);
		await Remote.DidNotReceiveWithAnyArgs().Acknowledge(
			default!,
			default!,
			default);
	}
}
