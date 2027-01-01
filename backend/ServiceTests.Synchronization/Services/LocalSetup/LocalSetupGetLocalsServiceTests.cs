using Business.Models.Constants;
using Business.Models.Entities.Config;
using DataAccess.Contracts;
using NSubstitute;
using NUnit.Framework;
using Synchronization.Contracts.Services.LocalSetups;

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
	public async Task AccessFailureIsIsolatedToDiscoveryAndDoesNotHideCancellation()
	{
		Local.GetSchemaVersion(Arg.Any<CancellationToken>()).Returns(Task.FromException<int>(new UnauthorizedAccessException()));
		LocalDiscoveryInfo discovery = await Service.GetLocals();
		Assert.That(discovery.Locals, Is.Empty);
		UnavailableLocalInfo file = discovery.Unavailable.Single();
		Assert.That(file.LocalDatasetKey, Is.EqualTo(LocalKey));
		Assert.That(file.FileName, Is.EqualTo(Path.GetFileName(Files.GetLocalPath(LocalKey))));
		Assert.That(file.Reason, Is.EqualTo(LocalReadFailure.AccessDenied));
		await Factory.Received(1).CloseLocal(LocalKey);
		Local.GetSchemaVersion(Arg.Any<CancellationToken>()).Returns(Task.FromException<int>(new OperationCanceledException()));
		Assert.ThrowsAsync<OperationCanceledException>(() => Service.GetLocals());
		await Factory.Received(2).CloseLocal(LocalKey);
	}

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
		LocalDiscoveryInfo discovery = await Service.GetLocals();
		Assert.That(discovery.Locals.Select(row => row.LocalDatasetKey), Is.EqualTo(new[] { key, LocalKey }));
		Assert.That(discovery.Unavailable, Is.Empty);
	}

	[Test]
	public async Task DiscoveryExcludesPartialLinksAndMismatchedKeys()
	{
		Current.OwnerKey = OwnerKey;
		LocalDiscoveryInfo discovery = await Service.GetLocals();
		Assert.That(discovery.Locals, Is.Empty);
		Assert.That(discovery.Unavailable.Single().Reason, Is.EqualTo(LocalReadFailure.InvalidOrIncompatible));
		Current.OwnerKey = null;
		Configuration.LocalDatasetKey = Guid.NewGuid().ToString();
		discovery = await Service.GetLocals();
		Assert.That(discovery.Locals, Is.Empty);
		Assert.That(discovery.Unavailable.Single().LocalDatasetKey, Is.EqualTo(LocalKey));
		await Factory.Received(2).CloseLocal(LocalKey);
	}
}
