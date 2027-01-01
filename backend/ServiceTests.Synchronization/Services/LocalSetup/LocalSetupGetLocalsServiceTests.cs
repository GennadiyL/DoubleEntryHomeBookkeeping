using Business.Models.Constants;
using Business.Models.Entities.Config;
using DataAccess.Contracts;
using NSubstitute;
using NUnit.Framework;

namespace ServiceTests.Synchronization.Services.LocalSetup;

/// <summary>
/// Checks Local discovery using independent database identities.
/// Ordering follows the display name regardless of case.
/// Corrupt links and mismatched keys stay out of the list.
/// </summary>
[TestFixture(Category = "Local")]
public sealed class LocalSetupGetLocalsServiceTests : LocalSetupServiceTestsBase
{
	[Test]
	public async Task SortsUsableLocalsByDisplayName()
	{
		string key = Guid.NewGuid().ToString();
		ILocalUnitOfWork other = Substitute.For<ILocalUnitOfWork>();
		Files.GetLocalKeys().Returns(new[] { LocalKey, key });
		Factory.CreateLocal(key).Returns(other);
		other.GetSchemaVersion(Arg.Any<CancellationToken>()).Returns(StorageValues.SchemaVersion);
		other.LocalConfigRepo.GetAll(Arg.Any<CancellationToken>()).Returns(new[]
		{
			new LocalConfig { LocalDatasetKey = key, DisplayName = "alpha", LastLocalEdit = Configuration.LastLocalEdit }
		});
		other.SystemConfigRepo.GetAll(Arg.Any<CancellationToken>()).Returns(new[] { Current });
		Assert.That((await Service.GetLocals()).Select(row => row.LocalDatasetKey), Is.EqualTo(new[] { key, LocalKey }));
	}

	[Test]
	public async Task DiscoveryExcludesPartialLinksAndMismatchedKeys()
	{
		Current.OwnerKey = OwnerKey;
		Assert.That(await Service.GetLocals(), Is.Empty);
		Current.OwnerKey = null;
		Configuration.LocalDatasetKey = Guid.NewGuid().ToString();
		Assert.That(await Service.GetLocals(), Is.Empty);
		await Factory.Received(2).CloseLocal(LocalKey);
	}
}
