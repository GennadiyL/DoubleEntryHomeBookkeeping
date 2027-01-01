using Business.Contracts.Services;
using Business.Contracts.Services.Currencies;
using Business.Models.Constants;
using Business.Models.Entities.Config;
using DataAccess.Contracts;
using DataAccess.Contracts.Commands;
using DataAccess.Core.Entities;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using NUnit.Framework;
using Shared.Contracts;
using Shared.Impl;
using Synchronization.Contracts.Adapters.Databases;
using Synchronization.Contracts.Adapters.Master;
using Synchronization.Contracts.Services.Databases;
using Synchronization.Impl;
using Tests.Common.Factories;

namespace ServiceTests.Synchronization.Services.LocalSetup;

/// <summary>
/// Composes the Local setup service with the production synchronization module.
/// Each test starts with one standalone Local and a matching downloadable publication.
/// The registry of files and the currency catalog provide deterministic inputs.
/// Local and Candidate repositories expose independent settings.
/// The Master adapter isolates remote publications and acknowledgements.
/// File streams use temporary storage and are deleted on disposal.
/// The real Local dataset operation handles detachment in the service scope.
/// </summary>
public abstract class LocalSetupServiceTestsBase
{
	protected const string OwnerKey = "51111111-1111-4111-8111-111111111111";
	protected const string MasterKey = "52222222-2222-4222-8222-222222222222";
	protected const string LocalKey = "53333333-3333-4333-8333-333333333333";
	private ServiceProvider _provider = null!;
	private IServiceScope _scope = null!;
	protected ILocalSetupService Service { get; private set; } = null!;
	protected ILocalSettings Settings { get; private set; } = null!;
	protected IDatabaseFiles Files { get; private set; } = null!;
	protected ILocalUnitOfWork Local { get; private set; } = null!;
	protected ICandidateUnitOfWork Candidate { get; private set; } = null!;
	protected IUnitOfWorkFactory Factory { get; private set; } = null!;
	protected IInstallCandidateCommand Install { get; private set; } = null!;
	protected IResetSynchronizationCommand Reset { get; private set; } = null!;
	protected IMasterAdapter Remote { get; private set; } = null!;
	protected SystemConfig Current { get; private set; } = null!;
	protected SystemConfig Downloaded { get; private set; } = null!;
	protected LocalConfig Configuration { get; private set; } = null!;

	[SetUp]
	public void SetUp()
	{
		Settings = Substitute.For<ILocalSettings>();
		Files = Substitute.For<IDatabaseFiles>();
		Local = Substitute.For<ILocalUnitOfWork>();
		Candidate = Substitute.For<ICandidateUnitOfWork>();
		Factory = Substitute.For<IUnitOfWorkFactory>();
		Install = Substitute.For<IInstallCandidateCommand>();
		Reset = Substitute.For<IResetSynchronizationCommand>();
		Remote = Substitute.For<IMasterAdapter>();
		Files.GetLocalKeys().Returns(new[] { LocalKey });
		Files.GetLocalPath(Arg.Any<string>()).Returns(call => Path.Combine("local", call.Arg<string>()));
		Files.GetCandidatePath(Arg.Any<string>()).Returns(call => Path.Combine("candidate", call.Arg<string>()));
		IFileService file = Substitute.For<IFileService>();
		file.Exists(Arg.Any<string>()).Returns(true);
		file.Open(
			Arg.Any<string>(),
			FileMode.CreateNew,
			FileAccess.Write,
			FileShare.None).Returns(call => SharedMockFactory.StreamFileService.Open(
				call.Arg<string>(),
				FileMode.CreateNew,
				FileAccess.Write,
				FileShare.None));
		Configuration = new LocalConfig
		{
			Id = Guid.NewGuid(),
			LocalDatasetKey = LocalKey,
			DisplayName = "Home",
			LastLocalEdit = SharedMockFactory.DateTimeService.UtcNow
		};
		Current = new SystemConfig { BaseCurrencyId = Guid.NewGuid(), AmountPrecision = 2, RatePrecision = 4 };
		Downloaded = new SystemConfig
		{
			BaseCurrencyId = Current.BaseCurrencyId,
			AmountPrecision = Current.AmountPrecision,
			RatePrecision = Current.RatePrecision,
			OwnerKey = OwnerKey,
			MasterDatasetKey = MasterKey
		};
		Factory.CreateLocal(LocalKey).Returns(Local);
		Factory.CreateCandidate(Arg.Any<string>()).Returns(Candidate);
		Local.GetSchemaVersion(Arg.Any<CancellationToken>()).Returns(StorageValues.SchemaVersion);
		Local.BeginTransaction(Arg.Any<CancellationToken>()).Returns(Substitute.For<IUnitOfWorkTransaction>());
		Candidate.BeginTransaction(Arg.Any<CancellationToken>()).Returns(Substitute.For<IUnitOfWorkTransaction>());
		Local.LocalConfigRepo.GetAll(Arg.Any<CancellationToken>()).Returns(new[] { Configuration });
		Local.SystemConfigRepo.GetAll(Arg.Any<CancellationToken>()).Returns(new[] { Current });
		Candidate.SystemConfigRepo.GetAll(Arg.Any<CancellationToken>()).Returns(new[] { Downloaded });
		Remote.Download(
			OwnerKey,
			Arg.Any<DownloadRequest>(),
			Arg.Any<CancellationToken>()).Returns(_ => new DownloadResponse
			{
				Revision = Downloaded.CurrentRevision,
				Content = new MemoryStream([1, 2, 3])
			});
		ICreateBackupCommand backup = Substitute.For<ICreateBackupCommand>();
		backup.CreateBackup(Local, Arg.Any<CancellationToken>()).Returns(_ => new MemoryStream([1, 2]));
		ICurrencyCatalogService catalog = Substitute.For<ICurrencyCatalogService>();
		catalog.GetById(Current.BaseCurrencyId, Arg.Any<CancellationToken>()).Returns(new CurrencyProfile
		{
			Id = Current.BaseCurrencyId,
			Code = "USD",
			EnglishName = "US Dollar",
			Symbol = "$"
		});

		ServiceCollection services = new();
		services.AddSharedModule();
		services.AddDatabaseSynchronization();
		services.AddSingleton<IConfiguration>(new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
		{
			[StorageValues.LocalDirectoryConfigurationKey] = Path.GetTempPath()
		}).Build());
		services.AddSingleton<IDateTimeService>(SharedMockFactory.DateTimeService);
		services.AddSingleton<IDirectoryService>(SharedMockFactory.DirectoryService);
		services.AddSingleton(file);
		services.AddSingleton(Factory);
		services.AddSingleton(Files);
		services.AddSingleton(Settings);
		services.AddSingleton(Install);
		services.AddSingleton(Reset);
		services.AddSingleton(Remote);
		services.AddSingleton(backup);
		services.AddSingleton(catalog);
		services.AddSingleton(Substitute.For<IValidateCandidateCommand>());
		services.AddSingleton(Substitute.For<IPrepareCandidateCommand>());
		services.AddSingleton(Substitute.For<ICleanDataFilesCommand>());
		_provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
		_scope = _provider.CreateScope();
		Service = _scope.ServiceProvider.GetRequiredService<ILocalSetupService>();
	}

	protected void LinkLocal()
	{
		Current.OwnerKey = OwnerKey;
		Current.MasterDatasetKey = MasterKey;
		Current.CurrentRevision = 3;
	}

	[TearDown]
	public void TearDown()
	{
		_scope.Dispose();
		_provider.Dispose();
	}
}
