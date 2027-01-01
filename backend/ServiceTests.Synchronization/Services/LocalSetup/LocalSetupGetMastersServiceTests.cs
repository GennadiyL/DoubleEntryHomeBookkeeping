using Exchange.Models.Databases;
using NSubstitute;
using NUnit.Framework;

namespace ServiceTests.Synchronization.Services.LocalSetup;

/// <summary>
/// Checks Master discovery for the active Owner.
/// The same Master key under another Owner cannot bind a Local.
/// </summary>
[TestFixture(Category = "Local")]
public sealed class LocalSetupGetMastersServiceTests : LocalSetupServiceTestsBase
{
	[TestCase(true)]
	[TestCase(false)]
	public async Task MatchesLocalByBothOwnerAndMaster(bool sameOwner)
	{
		LinkLocal();
		string caller = sameOwner ? OwnerKey : Guid.NewGuid().ToString();
		MasterPublicInfo publication = new() { MasterDatasetKey = MasterKey, State = MasterPublicState.Active };
		Remote.ListMasters(caller, Arg.Any<CancellationToken>()).Returns(new[] { publication });
		Assert.That((await Service.GetMasters(caller)).Single().MatchingLocal?.LocalDatasetKey,
			Is.EqualTo(sameOwner ? LocalKey : null));
	}
}
