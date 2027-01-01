using Exchange.Models.Databases;
using Master.Impl.Operations.MasterStorage;
using Business.Models.Constants;
using Business.Models.Entities.Config;
using Business.Models.Entities.Synchronizations;
using Business.Models.Exceptions;
using DataAccess.Contracts;
using DataAccess.Contracts.Commands;
using DataAccess.EntityFramework.SqLite;
using Master.Contracts.Services;
using Master.Contracts.Services.Synchronizations;
using Master.Impl;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using NUnit.Framework;
using Shared.Contracts;
using Shared.Contracts.Storage;
using Shared.Impl;

namespace UnitTests.EntityFramework.SqLite.Master;

/// <summary>
/// Verifies acknowledgement persistence using the production SQLite database.
/// Exercises each registered Local independently against the same Master.
/// The Owner lock serializes changes to acknowledgement metadata.
/// Checks the installed revision and the injected Master UTC timestamp together.
/// A repeated revision refreshes activity while an older revision changes nothing.
/// Initial revision zero is distinguished by its missing acknowledgement time.
/// Invalid identities and future revisions cannot modify persisted state.
/// Every test owns its database files and disposes scopes before cleanup.
/// </summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1001", Justification = "NUnit TearDown disposes the temporary store.")]
[TestFixture(Category = "Local")]
public sealed class MasterAcknowledgeTests
{
	private MasterTestStore _store = null!;
	private IDateTimeService _clock = null!;
	private static readonly DateTime Now = new(2026, 10, 26, 12, 0, 0, DateTimeKind.Utc);
	private string DatabasePath => _store.DatabasePath;

	[SetUp]
	public async Task SetUp()
	{
		_store = new MasterTestStore();
		await _store.Initialize(7);
		_clock = Substitute.For<IDateTimeService>();
		_clock.UtcNow.Returns(Now);
		using ServiceProvider provider = BuildProvider();
		using IServiceScope scope = provider.CreateScope();
		IMasterUnitOfWork unit = _store.OpenMaster(scope.ServiceProvider);
		unit.LocalRegistrationRepo.Add(new LocalRegistration { Id = Guid.NewGuid(), LocalDatasetKey = "other", Registered = Now });
		await unit.SaveChanges();
	}

	[TearDown]
	public void TearDown() => _store.Dispose();

	[TestCase("local", 0)]
	[TestCase("other", 0)]
	[TestCase("local", 5)]
	[TestCase("other", 5)]
	[TestCase("local", 7)]
	[TestCase("other", 7)]
	public async Task AcknowledgementPersistsWithoutAllocatingMasterRevision(string localKey, long installedRevision)
	{
		using ServiceProvider provider = BuildProvider();
		Assert.That((await Acknowledge(provider, Request(localKey, installedRevision))).IsSuccess, Is.True);
		using IServiceScope scope = provider.CreateScope();
		IMasterUnitOfWork unit = _store.OpenMaster(scope.ServiceProvider);
		LocalRegistration local = (await unit.LocalRegistrationRepo.GetByLocalDatasetKey(localKey))!;
		LocalRegistration other = (await unit.LocalRegistrationRepo.GetByLocalDatasetKey(localKey == "local" ? "other" : "local"))!;
		Assert.Multiple(() =>
		{
			Assert.That(local.SyncRevision, Is.EqualTo(installedRevision));
			Assert.That(local.SyncDateTime, Is.EqualTo(Now));
			Assert.That(local.SyncDateTime!.Value.Kind, Is.EqualTo(DateTimeKind.Utc));
			Assert.That(other.SyncRevision, Is.Zero);
			Assert.That(other.SyncDateTime, Is.Null);
		});
		Assert.That((await unit.SystemConfigRepo.GetAll()).Single().CurrentRevision, Is.EqualTo(7));
		Assert.That(await unit.LocalSyncBatchRepo.GetAll(), Is.Empty);
	}

	[TestCase("local")]
	[TestCase("other")]
	public async Task RepeatedReceiptRefreshesActivityAndOlderReceiptDoesNotRewindIt(string localKey)
	{
		using ServiceProvider provider = BuildProvider();
		await Acknowledge(provider, Request(localKey, 5));
		_clock.UtcNow.Returns(Now.AddDays(1));
		Assert.That((await Acknowledge(provider, Request(localKey, 5))).IsSuccess, Is.True);
		_clock.UtcNow.Returns(Now.AddDays(2));
		Assert.That((await Acknowledge(provider, Request(localKey, 3))).IsSuccess, Is.True);
		await AssertAcknowledgement(
			provider,
			localKey,
			5,
			Now.AddDays(1));
		Assert.That((await Acknowledge(provider, Request(localKey, 7))).IsSuccess, Is.True);
		await AssertAcknowledgement(
			provider,
			localKey,
			7,
			Now.AddDays(2));
	}

	[TestCase("local")]
	[TestCase("other")]
	public async Task RevisionZeroRefreshesActivity(string localKey)
	{
		using ServiceProvider provider = BuildProvider();
		using (IServiceScope scope = provider.CreateScope())
		{
			IMasterUnitOfWork unit = _store.OpenMaster(scope.ServiceProvider);
			SystemConfig config = (await unit.SystemConfigRepo.GetAll()).Single();
			config.CurrentRevision = 0;
			unit.SystemConfigRepo.Update(config);
			await unit.SaveChanges();
		}
		Assert.That((await Acknowledge(provider, Request(localKey, 0))).IsSuccess, Is.True);
		_clock.UtcNow.Returns(Now.AddDays(1));
		Assert.That((await Acknowledge(provider, Request(localKey, 0))).IsSuccess, Is.True);
		await AssertAcknowledgement(
			provider,
			localKey,
			0,
			Now.AddDays(1));
	}

	[TestCase("", "local", 0)]
	[TestCase(MasterTestStore.MasterKey, "", 0)]
	[TestCase(MasterTestStore.MasterKey, "local", -1)]
	[TestCase("wrong", "local", 0)]
	[TestCase(MasterTestStore.MasterKey, "unknown", 0)]
	[TestCase(MasterTestStore.MasterKey, "local", 8)]
	public async Task InvalidReceiptLeavesRegistrationUnchanged(string masterKey, string localKey, long revision)
	{
		using ServiceProvider provider = BuildProvider();
		AcknowledgeRequest request = new()
		{
			MasterDatasetKey = masterKey,
			LocalDatasetKey = localKey,
			InstalledRevision = revision
		};
		if (masterKey == "wrong" || localKey == "unknown")
		{
			MasterOperationException? error = Assert.ThrowsAsync<MasterOperationException>(() => Acknowledge(provider, request));
			Assert.That(error!.Failure, Is.EqualTo(localKey == "unknown" ? MasterFailure.RegistrationRemoved : MasterFailure.MasterUnavailable));
		}
		else
		{
			Assert.ThrowsAsync<InvalidSyncBatchException>(() => Acknowledge(provider, request));
		}
		await AssertAcknowledgement(
			provider,
			"local",
			0,
			null);
	}

	[Test]
	public async Task AcknowledgementWaitsForOwnerRelease()
	{
		using ServiceProvider provider = BuildProvider();
		Task<AcknowledgeResponse> pending;
		await using (await provider.GetRequiredService<IStorageLockFactory>().AcquireNamed(MasterTestStore.OwnerLock))
		{
			pending = Acknowledge(provider, Request("local", 7));
			Assert.That(pending.IsCompleted, Is.False);
		}
		Assert.That((await pending.WaitAsync(TimeSpan.FromSeconds(5))).IsSuccess, Is.True);
	}

	private ServiceProvider BuildProvider() =>
		_store.CreateProvider(services => services.AddSingleton(_clock));

	private async Task AssertAcknowledgement(
		ServiceProvider provider,
		string localKey,
		long revision,
		DateTime? time)
	{
		using IServiceScope scope = provider.CreateScope();
		LocalRegistration local = (await _store.OpenMaster(scope.ServiceProvider)
			.LocalRegistrationRepo.GetByLocalDatasetKey(localKey))!;
		Assert.That(local.SyncRevision, Is.EqualTo(revision));
		Assert.That(local.SyncDateTime, Is.EqualTo(time));
	}

	private static AcknowledgeRequest Request(string localKey, long revision) =>
		new() { MasterDatasetKey = MasterTestStore.MasterKey, LocalDatasetKey = localKey, InstalledRevision = revision };

	private static async Task<AcknowledgeResponse> Acknowledge(ServiceProvider provider, AcknowledgeRequest request)
	{
		using IServiceScope scope = provider.CreateScope();
		return await scope.ServiceProvider.GetRequiredService<IMasterService>().Acknowledge(request);
	}
}
