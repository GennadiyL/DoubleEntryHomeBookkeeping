using DataAccess.Core.Entities;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using NUnit.Framework;

namespace ServiceTests.Synchronization.Services.LocalSetup;

/// <summary>
/// Checks Local detachment and best effort notification.
/// A notification failure cannot roll back a committed disconnection.
/// An already standalone Local does not need another reset.
/// </summary>
[TestFixture(Category = "Local")]
public sealed class LocalSetupDisconnectLocalServiceTests : LocalSetupServiceTestsBase
{
	[Test]
	public async Task CommitsDetachmentEvenWhenNotificationFails()
	{
		LinkLocal();
		Remote.UnregisterLocal(
			OwnerKey,
			MasterKey,
			LocalKey,
			Arg.Any<CancellationToken>()).ThrowsAsync(new IOException());
		await Service.DisconnectLocal(LocalKey);
		Assert.That(Current.OwnerKey, Is.Null);
		Assert.That(Current.MasterDatasetKey, Is.Null);
		Assert.That(Current.CurrentRevision, Is.Zero);
		Received.InOrder(() =>
		{
			Local.CommitTransaction(Arg.Any<IUnitOfWorkTransaction>(), Arg.Any<CancellationToken>());
			Remote.UnregisterLocal(
				OwnerKey,
				MasterKey,
				LocalKey,
				Arg.Any<CancellationToken>());
		});
	}

	[Test]
	public async Task StandaloneLocalDoesNotRequireNotification()
	{
		await Service.DisconnectLocal(LocalKey);
		await Reset.DidNotReceiveWithAnyArgs().Reset(default!, default);
		await Remote.DidNotReceiveWithAnyArgs().UnregisterLocal(
			default!,
			default!,
			default!,
			default);
	}
}
