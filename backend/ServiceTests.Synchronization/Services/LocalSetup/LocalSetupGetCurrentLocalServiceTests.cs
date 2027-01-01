using NSubstitute;
using NUnit.Framework;

namespace ServiceTests.Synchronization.Services.LocalSetup;

/// <summary>
/// Verifies startup discovery of the selected Local.
/// An empty selection should not create a database.
/// An incompatible schema should preserve the user's selection.
/// A linked Local exposes its Master identity.
/// </summary>
[TestFixture(Category = "Local")]
public sealed class LocalSetupGetCurrentLocalServiceTests : LocalSetupServiceTestsBase
{
	[Test]
	public async Task MissingSelectionDoesNotOpenAnyLocal()
	{
		Settings.GetCurrentKey().Returns((string?)null);
		Assert.That(await Service.GetCurrentLocal(), Is.Null);
		Factory.DidNotReceiveWithAnyArgs().CreateLocal(default);
	}

	[Test]
	public async Task IncompatibleLocalIsClosedWithoutChangingTheSelection()
	{
		Settings.GetCurrentKey().Returns(LocalKey);
		Local.GetSchemaVersion(Arg.Any<CancellationToken>()).Returns(999);
		Assert.That(await Service.GetCurrentLocal(), Is.Null);
		await Factory.Received(1).CloseLocal(LocalKey);
		Settings.DidNotReceiveWithAnyArgs().SetCurrentKey(default!);
	}

	[Test]
	public async Task SelectedLocalIncludesItsOwnerAndMaster()
	{
		LinkLocal();
		Settings.GetCurrentKey().Returns(LocalKey);
		Assert.That((await Service.GetCurrentLocal())?.MasterDatasetKey, Is.EqualTo(MasterKey));
	}
}
