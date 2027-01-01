using Business.Contracts.Services;
using Business.Core.Entities;
using Business.Models.Constants;
using Business.Models.Entities;
using Business.Models.Entities.Config;
using Business.Models.Entities.Interfaces;
using Business.Models.Entities.Synchronizations;
using Business.Models.Enums;
using Business.Models.Exceptions;
using DataAccess.Contracts;
using DataAccess.Contracts.Commands;
using DataAccess.Contracts.Repositories.Base;
using DataAccess.Core.Entities;
using Exchange.Models.Databases;
using Exchange.Models.Synchronizations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using NUnit.Framework;
using Shared.Contracts;
using Shared.Impl;
using Synchronization.Contracts.Adapters.Databases;
using Synchronization.Contracts.Adapters.Master;
using Synchronization.Contracts.Services;
using Synchronization.Contracts.Services.Synchronizations;
using Synchronization.Impl;
using Tests.Common.Factories;

namespace ServiceTests.Synchronization.Services.Synchronization;

/// <summary>
/// Exercises both public synchronization overloads using production composition.
/// Capture, acceptance and download preparation run as real business operations.
/// DAL repositories and candidate commands are substitutes, with no SQLite dependency.
/// The Master adapter supplies authorization, transfer outcomes and receipt metadata.
/// Tests observe durable payloads, installed revisions and acknowledgement decisions.
/// Failures verify application outcomes and prohibited downstream work.
/// Progress callbacks run synchronously through an observable interface substitute.
/// Physical installation and database rollback remain covered by technology tests.
/// </summary>
[TestFixture(Category = "Local")]
public sealed class SynchronizationSynchronizeServiceTests
{
	private ServiceProvider _provider = null!;
	private IServiceScope _scope = null!;
	private ISynchronizationService _service = null!;
	private ILocalUnitOfWork _local = null!;
	private ICandidateUnitOfWork _candidate = null!;
	private IUnitOfWorkFactory _factory = null!;
	private const string OwnerKey = "51111111-1111-4111-8111-111111111111";
	private IMasterAdapter _master = null!;
	private IPrepareCandidateCommand _prepare = null!;
	private IInstallCandidateCommand _install = null!;
	private IValidateCandidateCommand _validate = null!;
	private IJsonService _json = null!;
	private LocalJson? _pending;
	private LocalConfig _configuration = null!;
	private SystemConfig _downloaded = null!;
	private LocalRegistration _registration = null!;

	[SetUp]
	public void SetUp()
	{
		_pending = null;
		_local = Substitute.For<ILocalUnitOfWork>();
		_candidate = Substitute.For<ICandidateUnitOfWork>();
		_factory = Substitute.For<IUnitOfWorkFactory>();
		_master = Substitute.For<IMasterAdapter>();
		_prepare = Substitute.For<IPrepareCandidateCommand>();
		_install = Substitute.For<IInstallCandidateCommand>();
		_validate = Substitute.For<IValidateCandidateCommand>();
		_factory.CreateLocal().Returns(_local);
		_factory.CreateCandidate().Returns(_candidate);
		_local.BeginTransaction(Arg.Any<CancellationToken>()).Returns(Substitute.For<IUnitOfWorkTransaction>());
		_candidate.BeginTransaction(Arg.Any<CancellationToken>()).Returns(Substitute.For<IUnitOfWorkTransaction>());
		_configuration = new LocalConfig { LocalDatasetKey = "local", AccountNameSeparator = "|" };
		SystemConfig system = new() { OwnerKey = OwnerKey, MasterDatasetKey = "master", BaseCurrencyId = Guid.NewGuid() };
		_downloaded = new SystemConfig { OwnerKey = OwnerKey, MasterDatasetKey = "master", BaseCurrencyId = system.BaseCurrencyId, CurrentRevision = 1 };
		_registration = new LocalRegistration { Id = Guid.NewGuid(), LocalDatasetKey = "local" };
		_local.LocalConfigRepo.GetAll(Arg.Any<CancellationToken>()).Returns(new[] { _configuration });
		_local.SystemConfigRepo.GetAll(Arg.Any<CancellationToken>()).Returns(new[] { system });
		_candidate.SystemConfigRepo.GetAll(Arg.Any<CancellationToken>()).Returns(new[] { _downloaded });
		_candidate.LocalRegistrationRepo.GetByLocalDatasetKey("local", Arg.Any<CancellationToken>()).Returns(_registration);
		_candidate.LocalSyncBatchRepo.GetBySyncKey(_registration.Id, Arg.Any<string>(), Arg.Any<CancellationToken>())
			.Returns(call => new LocalSyncBatch { LocalRegistrationId = _registration.Id, SyncKey = call.Arg<string>(), Revision = 1 });
		_local.LocalJsonRepo.GetById(EntitiesIds.LocalJsonId, Arg.Any<CancellationToken>()).Returns(_ => _pending);
		_local.LocalJsonRepo.When(repo => repo.Add(Arg.Any<LocalJson>())).Do(call => _pending = call.Arg<LocalJson>());
		_local.LocalJsonRepo.When(repo => repo.Update(Arg.Any<LocalJson>())).Do(call => _pending = call.Arg<LocalJson>());
		Empty(_local.AccountRepo); Empty(_local.AccountGroupRepo);
		Empty(_local.CategoryRepo); Empty(_local.CategoryGroupRepo);
		Empty(_local.CorrespondentRepo); Empty(_local.CorrespondentGroupRepo);
		Empty(_local.ProjectRepo); Empty(_local.ProjectGroupRepo);
		Empty(_local.ReportRepo); Empty(_local.ReportGroupRepo);
		Empty(_local.TemplateRepo); Empty(_local.TemplateGroupRepo);
		Empty(_local.TransactionRepo); Empty(_local.CurrencyRepo); Empty(_local.CurrencyRateRepo);
		_master.CheckAuthorization(OwnerKey, "master", "local", Arg.Any<CancellationToken>()).Returns(AuthorizationResult.Authorized);
		_master.Synchronize(OwnerKey, Arg.Any<SynchronizeRequest>(), Arg.Any<CancellationToken>()).Returns(new SynchronizeResponse { Revision = 1 });
		_master.Download(OwnerKey, Arg.Any<DownloadRequest>(), Arg.Any<CancellationToken>()).Returns(_ => new DownloadResponse { Revision = 1, Content = new MemoryStream([1, 2, 3]) });
		_master.Acknowledge(OwnerKey, Arg.Any<AcknowledgeRequest>(), Arg.Any<CancellationToken>()).Returns(new AcknowledgeResponse { IsSuccess = true });
		ServiceCollection services = new();
		services.AddSharedModule();
		services.AddDatabaseSynchronization();
		services.AddSingleton(Substitute.For<ILocalSettings>());
		services.AddSingleton(Substitute.For<ICreateBackupCommand>());
		services.AddSingleton(Substitute.For<ICurrencyCatalogService>());
		services.AddSingleton<IConfiguration>(new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
		{
			[StorageValues.LocalDirectoryConfigurationKey] = Path.GetTempPath()
		}).Build());
		services.AddSingleton<IDateTimeService>(SharedMockFactory.DateTimeService);
		services.AddSingleton<IFileService>(SharedMockFactory.StreamFileService);
		services.AddSingleton(_factory);
		services.AddSingleton(Substitute.For<IDatabaseFiles>());
		services.AddSingleton(Substitute.For<IResetSynchronizationCommand>());
		services.AddSingleton(_master);
		services.AddSingleton(_prepare);
		services.AddSingleton(_install);
		services.AddSingleton(_validate);
		services.AddSingleton(Substitute.For<ICleanDataFilesCommand>());
		_provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
		_scope = _provider.CreateScope();
		_service = _scope.ServiceProvider.GetRequiredService<ISynchronizationService>();
		_json = _scope.ServiceProvider.GetRequiredService<IJsonService>();
	}

	[TearDown]
	public void TearDown()
	{
		_scope.Dispose();
		_provider.Dispose();
	}

	[Test]
	public async Task CapturesInstallsAndAcknowledgesActualDownloadRevision()
	{
		AddChange();
		_downloaded.CurrentRevision = 2;
		_master.Download(OwnerKey, Arg.Any<DownloadRequest>(), Arg.Any<CancellationToken>()).Returns(_ => new DownloadResponse { Revision = 2, Content = new MemoryStream([1]) });
		SynchronizeInfo result = await _service.Synchronize();
		Assert.That(result.Outcome, Is.EqualTo(SynchronizationOutcome.Complete));
		Assert.That(result.Revision, Is.EqualTo(2));
		Assert.That(Pending().Batches.Single().Added.Single().Type, Is.EqualTo(nameof(Category)));
		await _prepare.Received(1).Prepare(
			_candidate,
			Arg.Is<LocalConfig>(config => config.AccountNameSeparator == "|"),
			Arg.Is<LocalJson>(row => _json.Deserialize<SyncContainer>(row.Json, null)!.Batches.Count == 0),
			Arg.Any<CancellationToken>());
		await _install.Received(1).InstallAfterSynchronization(Arg.Any<CancellationToken>());
		await _validate.Received(1).Validate(_candidate, Arg.Any<CancellationToken>());
		await _master.Received(1).Acknowledge(OwnerKey, Arg.Is<AcknowledgeRequest>(request => request.InstalledRevision == 2), Arg.Any<CancellationToken>());
		await _factory.Received(1).CloseLocal();
	}

	[Test]
	public async Task ProgressOverloadReportsAllExecutedStagesInOrder()
	{
		IProgress<SynchronizationStage> progress = Substitute.For<IProgress<SynchronizationStage>>();
		Assert.That((await _service.Synchronize(progress)).Outcome, Is.EqualTo(SynchronizationOutcome.Complete));
		Assert.That(progress.ReceivedCalls().Select(call => (SynchronizationStage)call.GetArguments()[0]!),
			Is.EqualTo(Enum.GetValues<SynchronizationStage>()));
	}

	[Test]
	public async Task CurrentDatasetSkipsDownloadAndReportsOnlyExecutedStages()
	{
		_master.Synchronize(OwnerKey, Arg.Any<SynchronizeRequest>(), Arg.Any<CancellationToken>()).Returns(new SynchronizeResponse { Revision = 0 });
		IProgress<SynchronizationStage> progress = Substitute.For<IProgress<SynchronizationStage>>();
		Assert.That((await _service.Synchronize(progress)).Outcome, Is.EqualTo(SynchronizationOutcome.Complete));
		await _master.DidNotReceiveWithAnyArgs().Download(OwnerKey, default!, default);
		Assert.That(Pending().Batches, Is.Empty);
		Assert.That(progress.ReceivedCalls().Select(call => (SynchronizationStage)call.GetArguments()[0]!),
			Is.EqualTo(new[] { SynchronizationStage.CheckingAccess, SynchronizationStage.CapturingChanges, SynchronizationStage.SynchronizingWithMaster, SynchronizationStage.Acknowledging }));
	}

	[TestCase(null)]
	[TestCase(" ")]
	public async Task MissingOwnerStopsBeforeAccessOrCapture(string? ownerKey)
	{
		SystemConfig config = (await _local.SystemConfigRepo.GetAll()).Single();
		config.OwnerKey = ownerKey;
		Assert.ThrowsAsync<InvalidSyncBatchException>(() => _service.Synchronize());
		Assert.That(_master.ReceivedCalls(), Is.Empty);
		Assert.That(_pending, Is.Null);
		await _local.DidNotReceiveWithAnyArgs().BeginTransaction(default);
	}

	[Test]
	public async Task LoginRequiredStopsBeforeCapture()
	{
		_master.CheckAuthorization(OwnerKey, "master", "local", Arg.Any<CancellationToken>()).Returns(AuthorizationResult.LoginRequired);
		Assert.That((await _service.Synchronize()).Outcome, Is.EqualTo(SynchronizationOutcome.AuthorizationRequired));
		Assert.That(_pending, Is.Null);
		await _local.DidNotReceiveWithAnyArgs().BeginTransaction(default);
		await _master.DidNotReceiveWithAnyArgs().Synchronize(OwnerKey, default!, default);
	}

	[TestCase(MasterFailure.MasterDeleted, SynchronizationStopReason.MasterDeleted)]
	[TestCase(MasterFailure.RegistrationRemoved, SynchronizationStopReason.RegistrationRemoved)]
	public async Task LostLinkDetachesLocalAndReturnsReason(MasterFailure failure, SynchronizationStopReason reason)
	{
		_factory.CreateLocal("local").Returns(_local);
		_master.CheckAuthorization(
			OwnerKey,
			"master",
			"local",
			Arg.Any<CancellationToken>()).ThrowsAsync(new MasterOperationException(failure, "Link no longer exists"));
		SystemConfig config = (await _local.SystemConfigRepo.GetAll()).Single();
		SynchronizeInfo result = await _service.Synchronize();
		Assert.That(result.Outcome, Is.EqualTo(SynchronizationOutcome.Disconnected));
		Assert.That(result.Reason, Is.EqualTo(reason));
		Assert.That(config.OwnerKey, Is.Null);
		Assert.That(config.MasterDatasetKey, Is.Null);
		await _local.Received(1).CommitTransaction(Arg.Any<IUnitOfWorkTransaction>(), CancellationToken.None);
		await _master.DidNotReceiveWithAnyArgs().Synchronize(
			default!,
			default!,
			default);
	}

	[TestCase(SynchronizationStopReason.TokenMissing, SynchronizationOutcome.AuthorizationRequired)]
	[TestCase(SynchronizationStopReason.TokenExpired, SynchronizationOutcome.AuthorizationRequired)]
	[TestCase(SynchronizationStopReason.TokenRejected, SynchronizationOutcome.AuthorizationRequired)]
	[TestCase(SynchronizationStopReason.ConnectionLost, SynchronizationOutcome.Deferred)]
	public async Task SubmissionStopRetainsCapturedBatch(SynchronizationStopReason reason, SynchronizationOutcome outcome)
	{
		AddChange();
		_master.Synchronize(OwnerKey, Arg.Any<SynchronizeRequest>(), Arg.Any<CancellationToken>()).ThrowsAsync(new MasterRequestException(reason, "Stopped"));
		SynchronizeInfo result = await _service.Synchronize();
		Assert.That(result.Outcome, Is.EqualTo(outcome));
		Assert.That(result.Reason, Is.EqualTo(reason));
		Assert.That(result.Checkpoint, Is.EqualTo(SynchronizationCheckpoint.Captured));
		Assert.That(Pending().Batches, Has.Count.EqualTo(1));
		await _master.DidNotReceiveWithAnyArgs().Download(OwnerKey, default!, default);
	}

	[Test]
	public async Task BusyRetryKeepsOriginalBatchIdentity()
	{
		AddChange();
		_master.Synchronize(OwnerKey, Arg.Any<SynchronizeRequest>(), Arg.Any<CancellationToken>()).ThrowsAsync(new MasterBusyException());
		Assert.That((await _service.Synchronize()).Reason, Is.EqualTo(SynchronizationStopReason.MasterBusy));
		string key = Pending().Batches.Single().SyncKey;
		_master.Synchronize(OwnerKey, Arg.Any<SynchronizeRequest>(), Arg.Any<CancellationToken>()).Returns(new SynchronizeResponse { Revision = 1 });
		Assert.That((await _service.Synchronize()).Outcome, Is.EqualTo(SynchronizationOutcome.Complete));
		Assert.That(Pending().Batches.Single().SyncKey, Is.EqualTo(key));
	}

	[Test]
	public async Task AcceptanceFailureRequestsRollbackWithoutSubmitting()
	{
		_local.CategoryRepo.AcceptChanges(Arg.Any<CancellationToken>()).ThrowsAsync(new IOException("Acceptance failed"));
		Assert.ThrowsAsync<IOException>(() => _service.Synchronize());
		await _local.Received(1).RollbackTransaction(Arg.Any<IUnitOfWorkTransaction>(), CancellationToken.None);
		await _master.DidNotReceiveWithAnyArgs().Synchronize(OwnerKey, default!, default);
		await _factory.Received(1).CloseLocal();
	}

	[TestCase("identity")]
	[TestCase("revision")]
	[TestCase("receipt")]
	public async Task InvalidCandidateIsNotInstalledOrAcknowledged(string invalid)
	{
		AddChange();
		if (invalid == "identity") { _downloaded.MasterDatasetKey = "other"; }
		if (invalid == "revision") { _downloaded.CurrentRevision = 2; }
		if (invalid == "receipt") { _candidate.LocalSyncBatchRepo.GetBySyncKey(_registration.Id, Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns((LocalSyncBatch?)null); }
		Assert.ThrowsAsync<InvalidSyncBatchException>(() => _service.Synchronize());
		await _install.DidNotReceiveWithAnyArgs().InstallAfterSynchronization(default);
		await _master.DidNotReceiveWithAnyArgs().Acknowledge(OwnerKey, default!, default);
		await _factory.Received(2).CloseCandidate();
	}

	[Test]
	public async Task CandidatePreparationFailureRollsBackBeforeInstallation()
	{
		_prepare.Prepare(
			_candidate,
			Arg.Any<LocalConfig>(),
			Arg.Any<LocalJson>(),
			Arg.Any<CancellationToken>()).ThrowsAsync(new IOException("Prepare failed"));
		Assert.ThrowsAsync<IOException>(() => _service.Synchronize());
		await _candidate.Received(1).RollbackTransaction(Arg.Any<IUnitOfWorkTransaction>(), CancellationToken.None);
		await _install.DidNotReceiveWithAnyArgs().InstallAfterSynchronization(default);
		await _master.DidNotReceiveWithAnyArgs().Acknowledge(OwnerKey, default!, default);
	}

	[Test]
	public async Task RejectedAcknowledgementReturnsInstalledCheckpoint()
	{
		_master.Acknowledge(OwnerKey, Arg.Any<AcknowledgeRequest>(), Arg.Any<CancellationToken>()).Returns(new AcknowledgeResponse { IsSuccess = false });
		SynchronizeInfo result = await _service.Synchronize();
		Assert.That(result.Outcome, Is.EqualTo(SynchronizationOutcome.Deferred));
		Assert.That(result.Reason, Is.EqualTo(SynchronizationStopReason.AcknowledgementNotAccepted));
		Assert.That(result.Checkpoint, Is.EqualTo(SynchronizationCheckpoint.Installed));
	}

	[TestCase(false)]
	[TestCase(true)]
	public async Task PreCancelledOverloadsDoNotOpenLocal(bool withProgress)
	{
		CancellationToken token = new(true);
		SynchronizeInfo result = withProgress ? await _service.Synchronize(null, token) : await _service.Synchronize(token);
		Assert.That(result.Outcome, Is.EqualTo(SynchronizationOutcome.Cancelled));
		_factory.DidNotReceive().CreateLocal();
	}

	[TestCase(SynchronizationStage.CapturingChanges, SynchronizationCheckpoint.None)]
	[TestCase(SynchronizationStage.SynchronizingWithMaster, SynchronizationCheckpoint.Captured)]
	[TestCase(SynchronizationStage.Acknowledging, SynchronizationCheckpoint.Installed)]
	public async Task CancellationPreservesLastCompletedCheckpoint(SynchronizationStage stage, SynchronizationCheckpoint checkpoint)
	{
		using CancellationTokenSource cancellation = new();
		IProgress<SynchronizationStage> progress = Substitute.For<IProgress<SynchronizationStage>>();
		progress.When(receiver => receiver.Report(stage)).Do(_ => cancellation.Cancel());
		_master.Synchronize(OwnerKey, Arg.Any<SynchronizeRequest>(), Arg.Any<CancellationToken>()).Returns(call =>
		{
			call.Arg<CancellationToken>().ThrowIfCancellationRequested();
			return new SynchronizeResponse { Revision = 1 };
		});
		_master.Acknowledge(OwnerKey, Arg.Any<AcknowledgeRequest>(), Arg.Any<CancellationToken>()).Returns(call =>
		{
			call.Arg<CancellationToken>().ThrowIfCancellationRequested();
			return new AcknowledgeResponse { IsSuccess = true };
		});
		SynchronizeInfo result = await _service.Synchronize(progress, cancellation.Token);
		Assert.That(result.Outcome, Is.EqualTo(SynchronizationOutcome.Cancelled));
		Assert.That(result.Checkpoint, Is.EqualTo(checkpoint));
		await _factory.Received(1).CloseLocal();
	}

	[Test]
	public async Task FailedInstallationNeverAcknowledges()
	{
		_install.InstallAfterSynchronization(Arg.Any<CancellationToken>()).ThrowsAsync(new IOException("Installation failed"));
		Assert.ThrowsAsync<IOException>(() => _service.Synchronize());
		await _master.DidNotReceiveWithAnyArgs().Acknowledge(OwnerKey, default!, default);
		await _factory.Received(2).CloseCandidate();
	}

	[Test]
	public async Task DownloadConnectionLossReturnsSubmittedCheckpoint()
	{
		_master.Download(OwnerKey, Arg.Any<DownloadRequest>(), Arg.Any<CancellationToken>()).ThrowsAsync(new MasterRequestException(SynchronizationStopReason.ConnectionLost, "Disconnected"));
		SynchronizeInfo result = await _service.Synchronize();
		Assert.That(result.Outcome, Is.EqualTo(SynchronizationOutcome.Deferred));
		Assert.That(result.Checkpoint, Is.EqualTo(SynchronizationCheckpoint.Submitted));
		await _install.DidNotReceiveWithAnyArgs().InstallAfterSynchronization(default);
		await _master.DidNotReceiveWithAnyArgs().Acknowledge(OwnerKey, default!, default);
	}

	[TestCase("identity")]
	[TestCase("revision")]
	[TestCase("format")]
	public async Task InvalidPendingContainerStopsBeforeAuthorization(string invalid)
	{
		SyncContainer container = new()
		{
			FormatVersion = invalid == "format" ? -1 : SyncContainer.CurrentFormatVersion,
			SchemaVersion = 1, MasterDatasetKey = invalid == "identity" ? "other" : "master",
			LocalDatasetKey = "local", Revision = invalid == "revision" ? 1 : 0
		};
		_pending = new LocalJson { Json = _json.Serialize(container) };
		Assert.ThrowsAsync<InvalidSyncBatchException>(() => _service.Synchronize());
		await _master.DidNotReceiveWithAnyArgs().CheckAuthorization(OwnerKey, default!, default!, default);
	}

	[Test]
	public async Task OlderMasterRevisionIsRejectedBeforeDownload()
	{
		(await _local.SystemConfigRepo.GetAll()).Single().CurrentRevision = 2;
		Assert.ThrowsAsync<InvalidSyncBatchException>(() => _service.Synchronize());
		await _master.DidNotReceiveWithAnyArgs().Download(OwnerKey, default!, default);
		await _master.DidNotReceiveWithAnyArgs().Acknowledge(OwnerKey, default!, default);
	}

	private void AddChange()
	{
		_local.CategoryRepo.GetChanges(Arg.Any<CancellationToken>()).Returns(new[] { new Category { Id = Guid.NewGuid(), GroupId = RootsIds.CategoryGroupId, Name = "Food" } });
		_local.CategoryRepo.AcceptChanges(Arg.Any<CancellationToken>()).Returns(_ =>
		{
			Empty(_local.CategoryRepo);
			return 1;
		});
	}

	private SyncContainer Pending() => _json.Deserialize<SyncContainer>(_pending!.Json)!;

	private static void Empty<T>(ITrackedRepository<T> repository) where T : class, IBaseEntity, ITrackedEntity =>
		repository.GetChanges(Arg.Any<CancellationToken>()).Returns(Array.Empty<T>());
}
