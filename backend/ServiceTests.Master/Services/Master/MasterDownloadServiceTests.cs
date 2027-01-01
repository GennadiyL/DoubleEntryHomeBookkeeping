using Exchange.Models.Databases;
using Business.Models.Exceptions;
using Master.Contracts.Services.Synchronizations;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using NUnit.Framework;
using Shared.Contracts.Storage;

namespace ServiceTests.Master.Services.Master;

/// <summary>
/// Exercises downloads through the registered Master service and storage operation.
/// DAL metadata and object storage are independent substitutes.
/// Returned bytes and revisions must describe the selected published snapshot.
/// Revision zero uses the main database without requiring a published snapshot.
/// Minimum revision is a lower bound rather than an exact revision request.
/// Validation and cancellation must prevent unnecessary external access.
/// Storage failures propagate while the service closes its temporary DAL scope.
/// Physical files and concurrent download directories have separate SQLite tests.
/// </summary>
[TestFixture(Category = "Local")]
public sealed class MasterDownloadServiceTests : MasterServiceTestsBase
{
	[TestCase(0, 0, 1)]
	[TestCase(7, 0, 2)]
	[TestCase(7, 7, 2)]
	public async Task ReturnsSelectedRevisionAndOwnedContent(long revision, long minimum, int reads)
	{
		Config.CurrentRevision = revision;
		DownloadResponse result = await Service.Download(Request(minimum));
		using Stream content = result.Content;
		Assert.That(result.Revision, Is.EqualTo(revision));
		Assert.That(content.Position, Is.Zero);
		Assert.That(((MemoryStream)content).ToArray(), Is.EqualTo(new byte[] { 1, 2, 3, 4 }));
		await Storage.Received(reads).Read(Arg.Any<string>(), Arg.Any<Stream>(), Arg.Any<IStorageLock?>(), Arg.Any<CancellationToken>());
		await Locks.Received(1).AcquireNamed(OwnerLock, Arg.Any<CancellationToken>());
		await Lease.Received(1).DisposeAsync();
		await Factory.Received(1).CloseMaster(MasterKey, Arg.Any<string>());
	}

	[TestCase("", LocalKey, 0)]
	[TestCase(MasterKey, "", 0)]
	[TestCase(MasterKey, LocalKey, -1)]
	public async Task InvalidRequestDoesNotReadStorage(string master, string local, long minimum)
	{
		Assert.ThrowsAsync<InvalidSyncBatchException>(() => Service.Download(new DownloadRequest { MasterDatasetKey = master, LocalDatasetKey = local, MinimumRevision = minimum }));
		await Storage.DidNotReceiveWithAnyArgs().Read(default!, default!, default, default);
	}

	[TestCase("revision")]
	[TestCase("identity")]
	public async Task InvalidMetadataRejectsDownloadAndClosesDatabase(string invalid)
	{
		if (invalid == "identity") { Config.MasterDatasetKey = "another"; }
		Assert.ThrowsAsync<InvalidSyncBatchException>(() => Service.Download(Request(invalid == "revision" ? 1 : 0)));
		await Factory.Received(1).CloseMaster(MasterKey, Arg.Any<string>());
	}

	[Test]
	public async Task SnapshotFailurePropagatesAfterClosingMetadata()
	{
		Config.CurrentRevision = 7;
		Storage.Read(Arg.Is<string>(name => name.EndsWith("7.db", StringComparison.Ordinal)), Arg.Any<Stream>(), Arg.Any<IStorageLock?>(), Arg.Any<CancellationToken>()).ThrowsAsync(new IOException("Unavailable"));
		Assert.ThrowsAsync<IOException>(() => Service.Download(Request(0)));
		await Factory.Received(1).CloseMaster(MasterKey, Arg.Any<string>());
	}

	[Test]
	public async Task PreCancelledDoesNotReadStorage()
	{
		Assert.CatchAsync<OperationCanceledException>(() => Service.Download(Request(0), new CancellationToken(true)));
		await Storage.DidNotReceiveWithAnyArgs().Read(default!, default!, default, default);
	}

	[Test]
	public void MissingRegistrationReportsRemoval()
	{
		Unit.LocalRegistrationRepo.GetByLocalDatasetKey(LocalKey, Arg.Any<CancellationToken>())
			.Returns((Business.Models.Entities.Synchronizations.LocalRegistration?)null);
		Unit.LocalRegistrationRepo.GetAll(Arg.Any<CancellationToken>()).Returns(Array.Empty<Business.Models.Entities.Synchronizations.LocalRegistration>());
		MasterOperationException? error = Assert.ThrowsAsync<MasterOperationException>(() => Service.Download(Request(0)));
		Assert.That(error!.Failure, Is.EqualTo(MasterFailure.RegistrationRemoved));
	}

	private static DownloadRequest Request(long minimum) => new() { MasterDatasetKey = MasterKey, LocalDatasetKey = LocalKey, MinimumRevision = minimum };
}
