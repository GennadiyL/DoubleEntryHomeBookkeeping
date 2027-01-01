using NSubstitute;
using NUnit.Framework;

namespace ServiceTests.Synchronization.Services.LocalSetup;

/// <summary>
/// Checks when an explicit Local selection can change startup settings.
/// A missing base currency makes the selection unusable.
/// </summary>
[TestFixture(Category = "Local")]
public sealed class LocalSetupOpenLocalServiceTests : LocalSetupServiceTestsBase
{
	[Test]
	public async Task ValidSelectionPersistsTheDatasetKey()
	{
		await Service.OpenLocal(LocalKey);
		Settings.Received(1).SetCurrentKey(LocalKey);
	}

	[Test]
	public void UnavailableSelectionDoesNotReplaceCurrentLocal()
	{
		Current.BaseCurrencyId = Guid.Empty;
		Assert.ThrowsAsync<InvalidDataException>(() => Service.OpenLocal(LocalKey));
		Settings.DidNotReceiveWithAnyArgs().SetCurrentKey(default!);
	}
}
