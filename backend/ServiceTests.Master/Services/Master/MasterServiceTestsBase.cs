using Business.Models.Constants;
using Business.Models.Entities;
using Business.Models.Entities.Reporting;
using Business.Models.Entities.Config;
using Business.Models.Entities.Synchronizations;
using DataAccess.Contracts;
using DataAccess.Contracts.Commands;
using DataAccess.Core.Entities;
using Master.Contracts.Services;
using Master.Impl;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using NUnit.Framework;
using Shared.Contracts;
using Shared.Contracts.Config;
using Shared.Contracts.Storage;
using Shared.Impl;
using Tests.Common.Factories;
using Tests.Common.Mocks.Shared;

namespace ServiceTests.Master.Services.Master;

/// <summary>
/// Composes the complete Master business flow through production registrations.
/// Substitutes only DAL commands, repositories and external storage boundaries.
/// Merge, validation, consistency restoration and storage operations remain real.
/// Seeds the protected catalog graph required by the synchronization contract.
/// Shared serialization remains real so receipt hashes use production payloads.
/// Scratch streams satisfy FileStream contracts without opening application files.
/// Each fixture owns a provider and scope and resolves the public service once.
/// SQLite atomicity and real file publication belong to technology tests.
/// </summary>
public abstract class MasterServiceTestsBase
{
	private ServiceProvider _provider = null!;
	private IServiceScope _scope = null!;
	protected IMasterService Service { get; private set; } = null!;
	protected IMasterUnitOfWork Unit { get; private set; } = null!;
	protected IUnitOfWorkFactory Factory { get; private set; } = null!;
	protected IStorageProcessor Storage { get; private set; } = null!;
	protected IStorageLockFactory Locks { get; private set; } = null!;
	protected ICreateSnapshotCommand Snapshot { get; private set; } = null!;
	protected SystemConfig Config { get; private set; } = null!;
	protected LocalRegistration Local { get; private set; } = null!;
	protected List<LocalSyncBatch> Receipts { get; private set; } = null!;

	[SetUp]
	public void SetUp()
	{
		Unit = Substitute.For<IMasterUnitOfWork>();
		Factory = Substitute.For<IUnitOfWorkFactory>();
		Storage = Substitute.For<IStorageProcessor>();
		Locks = Substitute.For<IStorageLockFactory>();
		Snapshot = Substitute.For<ICreateSnapshotCommand>();
		IStorageProcessorFactory processors = Substitute.For<IStorageProcessorFactory>();
		processors.CreateProcessor().Returns(Storage);
		Locks.TryAcquire(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(Substitute.For<IStorageLock>());
		Unit.MasterDatasetKey.Returns("master");
		Factory.CreateMaster("master").Returns(Unit);
		Factory.CreateMaster("master", Arg.Any<string>()).Returns(Unit);
		Unit.BeginTransaction(Arg.Any<CancellationToken>()).Returns(Substitute.For<IUnitOfWorkTransaction>());
		Config = new SystemConfig
			{ MasterDatasetKey = "master", BaseCurrencyId = Guid.NewGuid(), AmountPrecision = 2, RatePrecision = 4 };
		Local = new LocalRegistration { Id = Guid.NewGuid(), LocalDatasetKey = "local" };
		Unit.SystemConfigRepo.GetAll(Arg.Any<CancellationToken>()).Returns(new[] { Config });
		Unit.LocalRegistrationRepo.GetByLocalDatasetKey("local", Arg.Any<CancellationToken>()).Returns(Local);
		Unit.LocalRegistrationRepo.GetById(Local.Id, Arg.Any<CancellationToken>()).Returns(Local);
		Receipts = [];
		Unit.LocalSyncBatchRepo.GetAll(Arg.Any<CancellationToken>()).Returns(_ => Receipts);
		Unit.LocalSyncBatchRepo.GetBySyncKey(Local.Id, Arg.Any<string>(), Arg.Any<CancellationToken>())
			.Returns(call => Receipts.SingleOrDefault(receipt => receipt.SyncKey == call.Arg<string>()));
		Unit.LocalSyncBatchRepo.
			When(repo => repo.Add(Arg.Any<LocalSyncBatch>())).Do(call => Receipts.Add(call.Arg<LocalSyncBatch>()));
		SeedCatalogs();
		ServiceCollection services = new();
		services.AddSharedModule();
		services.AddMasterModule();
		services.AddSingleton<IConfiguration>(new ConfigurationBuilder().Build());
		services.AddSingleton<IConfigurationService>(new MockConfigurationService(Path.GetTempPath()));
		services.AddSingleton<IDateTimeService>(SharedMockFactory.DateTimeService);
		services.AddSingleton<IDirectoryService>(SharedMockFactory.DirectoryService);
		services.AddSingleton<IFileService>(SharedMockFactory.StreamFileService);
		services.AddSingleton(Factory);
		services.AddSingleton(Storage);
		services.AddSingleton(processors);
		services.AddSingleton(Locks);
		services.AddSingleton(Snapshot);
		services.AddSingleton(Substitute.For<ICleanDataFilesCommand>());
		_provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
		_scope = _provider.CreateScope();
		Service = _scope.ServiceProvider.GetRequiredService<IMasterService>();
	}

	[TearDown]
	public void TearDown()
	{
		_scope.Dispose();
		_provider.Dispose();
	}

	private void SeedCatalogs()
	{
		Unit.CategoryRepo.GetAll(Arg.Any<CancellationToken>()).Returns(Array.Empty<Category>());
		Unit.CorrespondentRepo.GetAll(Arg.Any<CancellationToken>()).Returns(Array.Empty<Correspondent>());
		Unit.ProjectRepo.GetAll(Arg.Any<CancellationToken>()).Returns(Array.Empty<Project>());
		Unit.TemplateRepo.GetAll(Arg.Any<CancellationToken>()).Returns(Array.Empty<Template>());
		Unit.ReportRepo.GetAll(Arg.Any<CancellationToken>()).Returns(Array.Empty<Business.Models.Entities.Reporting.Report>());
		Unit.TransactionRepo.GetAll(Arg.Any<CancellationToken>()).Returns(Array.Empty<Transaction>());
		Unit.TransactionEntryRepo.GetAll(Arg.Any<CancellationToken>()).Returns(Array.Empty<TransactionEntry>());
		Unit.TemplateEntryRepo.GetAll(Arg.Any<CancellationToken>()).Returns(Array.Empty<TemplateEntry>());
		Unit.CurrencyRepo.GetAll(Arg.Any<CancellationToken>()).
			Returns(new[] { new Currency
			{
				Id = Config.BaseCurrencyId,
				Code = "USD",
				Name = "Dollar",
				Symbol = "$",
				EnglishName = "Dollar",
				EditRevision = 0
			} });
		Unit.CurrencyRateRepo.GetAll(Arg.Any<CancellationToken>()).Returns(new[] { new CurrencyRate
			{ Id = Guid.NewGuid(), CurrencyId = Config.BaseCurrencyId, Currency = null!,
				Date = AppValues.InitialDate, Rate = 1, EditRevision = 0 } });
		Unit.AccountRepo.GetAll(Arg.Any<CancellationToken>()).Returns(new[] { new Account
			{ Id = EntitiesIds.BalancingAccountId, GroupId = RootsIds.AccountGroupId,
				CurrencyId = Config.BaseCurrencyId, Name = "Balance", EditRevision = 0 } });
		Unit.AccountGroupRepo.GetAll(Arg.Any<CancellationToken>()).Returns(new[] { new AccountGroup
			{ Id = RootsIds.AccountGroupId, ParentId = RootsIds.AccountGroupId, Name = "Root", EditRevision = 0 } });
		Unit.CategoryGroupRepo.GetAll(Arg.Any<CancellationToken>()).Returns(new[] { new CategoryGroup
			{ Id = RootsIds.CategoryGroupId, ParentId = RootsIds.CategoryGroupId, Name = "Root", EditRevision = 0 } });
		Unit.CorrespondentGroupRepo.GetAll(Arg.Any<CancellationToken>()).Returns(new[] { new CorrespondentGroup
			{ Id = RootsIds.CorrespondentGroupId, ParentId = RootsIds.CorrespondentGroupId, Name = "Root", EditRevision = 0 } });
		Unit.ProjectGroupRepo.GetAll(Arg.Any<CancellationToken>()).Returns(new[] { new ProjectGroup
			{ Id = RootsIds.ProjectGroupId, ParentId = RootsIds.ProjectGroupId, Name = "Root", EditRevision = 0 } });
		Unit.TemplateGroupRepo.GetAll(Arg.Any<CancellationToken>()).Returns(new[] { new TemplateGroup
			{ Id = RootsIds.TemplateGroupId, ParentId = RootsIds.TemplateGroupId, Name = "Root", EditRevision = 0 } });
		Unit.ReportGroupRepo.GetAll(Arg.Any<CancellationToken>()).Returns(new[] { new ReportGroup
			{ Id = RootsIds.ReportGroupId, ParentId = RootsIds.ReportGroupId, Name = "Root", EditRevision = 0 } });
	}
}
