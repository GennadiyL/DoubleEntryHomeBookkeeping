using Business.Contracts.Services;
using Business.Contracts.Services.Currencies;
using DataAccess.Contracts;
using Dehb.WinUi.Hosting;
using Dehb.WinUi.Setups;
using Dehb.WinUi.Synchronizations;
using Master.Contracts.Services.Security;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using NUnit.Framework;
using Security.Contracts.Authentication;
using Shared.Contracts;
using Shared.Impl;
using Shared.NLog;
using Synchronization.Contracts.Adapters.Master;
using Synchronization.Contracts.Services;
using Synchronization.Contracts.Services.LocalSetups;
using Synchronization.Contracts.Services.Diagnostics;
using Synchronization.Contracts.Services.Synchronizations;
using ISynchronizationService = Synchronization.Contracts.Services.ISynchronizationService;

namespace UnitTests.WinUi;

/// <summary>
/// Exercises the Windows host registrations without opening native windows.
/// Each test uses fresh Local files and an isolated in-process Master registry.
/// Silent credential acquisition is the only substituted external interaction.
/// Opening or creating a standalone Local must leave Master storage untouched.
/// A scoped Owner must be verified before Master services can read its key.
/// Simulated cache failures and identity mismatches cannot change a Local link.
/// Report checks use the same presentation model as the Windows dialog.
/// </summary>
[TestFixture(Category = "Local")]
public sealed class DatabasesTests
{
	private DirectoryInfo _root = null!;
	private ServiceProvider _application = null!;
	private ServiceProvider _services = null!;
	private IAccessTokenProvider _tokens = null!;
	private string _owner = null!;
	private string Server => Path.Combine(_root.FullName, "Masters");

	[SetUp]
	public void Setup()
	{
		_root = Directory.CreateTempSubdirectory("dehb-windows-");
		_owner = Guid.NewGuid().ToString();
		IConfiguration configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
		{
			["NLog:Directory"] = Path.Combine(_root.FullName, "Logs"),
			["DataAccess:LocalDirectory"] = Path.Combine(_root.FullName, "Databases"),
			["fileStorage:Root"] = Server
		}).Build();
		ServiceCollection application = new();
		application.AddSingleton(configuration);
		application.AddSharedModule();
		application.AddNLogModule();
		_application = application.BuildServiceProvider();
		ServiceCollection services = BusinessHost.ConfigureServices(configuration, _application.GetRequiredService<ILogService>());
		_tokens = Substitute.For<IAccessTokenProvider>();
		_tokens.AcquireAccessToken(_owner, Arg.Any<CancellationToken>()).Returns("verified");
		services.AddSingleton(_tokens);
		_services = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
	}

	[TearDown]
	public async Task Cleanup()
	{
		await _services.DisposeAsync();
		await _application.DisposeAsync();
		_root.Delete(true);
	}

	private async Task<string> Create(string name)
	{
		await using AsyncServiceScope scope = _services.CreateAsyncScope();
		ICurrencyCatalogService catalog = scope.ServiceProvider.GetRequiredService<ICurrencyCatalogService>();
		CurrencyProfile currency = (await catalog.GetAll()).Single(row => row.Code == "EUR");
		ILocalSetupService setup = scope.ServiceProvider.GetRequiredService<ILocalSetupService>();
		return await setup.CreateLocal(new CreateLocalParam { DisplayName = name, BaseCurrencyId = currency.Id });
	}

	[Test]
	public async Task OfflineSelectionPersistsOnlySuccessfulOpen()
	{
		await using AsyncServiceScope scope = _services.CreateAsyncScope();
		ILocalSetupService setup = scope.ServiceProvider.GetRequiredService<ILocalSetupService>();
		Assert.That(await setup.GetCurrentLocal(), Is.Null);
		string first = await Create("Travel");
		string second = await Create("Family");
		await setup.OpenLocal(first);
		await setup.OpenLocal(second);
		Assert.ThrowsAsync<InvalidDataException>(() => setup.OpenLocal(Guid.NewGuid().ToString()));
		await using AsyncServiceScope reopened = _services.CreateAsyncScope();
		ILocalSetupService service = reopened.ServiceProvider.GetRequiredService<ILocalSetupService>();
		Assert.That((await service.GetCurrentLocal())?.LocalDatasetKey, Is.EqualTo(second));
		Assert.That((await service.GetLocals()).Locals.Select(row => row.DisplayName), Is.EquivalentTo(new[] { "Family", "Travel" }));
		Assert.That(Directory.Exists(Server), Is.False);
		Assert.That(_tokens.ReceivedCalls(), Is.Empty);
	}

	[Test]
	public async Task LockedLocalExplainsBlockedCommandsAndRetryRestoresThem()
	{
		string key = await Create("Family");
		string other = await Create("Travel");
		await using AsyncServiceScope scope = _services.CreateAsyncScope();
		ILocalSetupService setup = scope.ServiceProvider.GetRequiredService<ILocalSetupService>();
		string path = scope.ServiceProvider.GetRequiredService<IDatabaseFiles>().GetLocalPath(key);
		LocalAvailability panel = new();
		panel.Update(await setup.GetLocals());
		Assert.That(panel.CanVerifyLinksAndNames, Is.True);
		using (File.Open(
			path,
			FileMode.Open,
			FileAccess.ReadWrite,
			FileShare.None))
		{
			Exception? error = Assert.CatchAsync<Exception>(() => Create("Another"));
			Assert.That(LocalAvailability.IsAccessFailure(error!), Is.True);
			LocalDiscoveryInfo discovery = await setup.GetLocals();
			ILogService logService = scope.ServiceProvider.GetRequiredService<ISharedContext>().LogService;
			Assert.That(logService, Is.SameAs(_application.GetRequiredService<ILogService>()));
			string log = Directory.GetFiles(Path.Combine(_root.FullName, "Logs"), "*.log").Single();
			Assert.That(await File.ReadAllTextAsync(log), Does.Contain("Skipping an inaccessible Local during discovery."));
			panel.Update(discovery);
			Assert.That(panel.Locals.Single().LocalDatasetKey, Is.EqualTo(other));
			Assert.That(panel.CanVerifyLinksAndNames, Is.False);
			Assert.That(panel.Restriction, Does.Contain("Create Local").And.Contain("duplicate names"));
			Assert.That(panel.Restriction, Does.Contain("Browse Masters").And.Contain("Master links"));
			Assert.That(panel.Warning(), Does.Contain("Family").And.Contain(Path.GetFileName(path)));
			Assert.That(panel.CreateError(), Does.Contain("name").And.Contain("Family").And.Contain("try again"));
			LocalAvailability startup = new();
			startup.Update(discovery);
			Assert.That(startup.Warning(), Does.Contain(Path.GetFileName(path)).And.Not.Contain("Family"));
		}
		panel.Update(await setup.GetLocals());
		Assert.That(panel.Warning(), Is.Null);
		Assert.That(panel.Restriction, Is.Null);
		Assert.That(panel.Locals, Has.Count.EqualTo(2));
		Assert.That(panel.CanVerifyLinksAndNames, Is.True);
		Assert.That(await Create("Another"), Is.Not.Empty);
	}

	[Test]
	public async Task MissingFolderIsEmptyButDeniedAccessAndDisappearingFilesBlockCreation()
	{
		IConfiguration configuration = _services.GetRequiredService<IConfiguration>();
		ServiceCollection services = BusinessHost.ConfigureServices(configuration, _application.GetRequiredService<ILogService>());
		IDirectoryService folders = Substitute.For<IDirectoryService>();
		services.AddSingleton(folders);
		await using ServiceProvider provider = services.BuildServiceProvider();
		await using AsyncServiceScope scope = provider.CreateAsyncScope();
		ILocalSetupService setup = scope.ServiceProvider.GetRequiredService<ILocalSetupService>();
		string path = scope.ServiceProvider.GetRequiredService<IDatabaseFiles>().GetLocalPath(Guid.NewGuid().ToString());
		folders.GetFiles(Arg.Any<string>(), "local_*.db").Returns(
			_ => throw new DirectoryNotFoundException(),
			_ => throw new UnauthorizedAccessException(),
			_ => [path]);
		Assert.That((await setup.GetLocals()).Unavailable, Is.Empty);
		Assert.ThrowsAsync<UnauthorizedAccessException>(() => setup.GetLocals());
		LocalDiscoveryInfo discovery = await setup.GetLocals();
		Assert.That(discovery.Unavailable.Single().Reason, Is.EqualTo(LocalReadFailure.ReadError));
		Assert.ThrowsAsync<FileNotFoundException>(() => setup.CreateLocal(new CreateLocalParam
		{
			DisplayName = "Travel",
			BaseCurrencyId = Guid.NewGuid()
		}));
	}

	[Test]
	public void OnlyAccessFailuresBlockNameAndLinkChecks()
	{
		LocalAvailability panel = new();
		panel.Update(null);
		Assert.That(panel.CanVerifyLinksAndNames, Is.False);
		Assert.That(panel.Warning(), Does.Contain("folder"));
		UnavailableLocalInfo file = new()
		{
			LocalDatasetKey = Guid.NewGuid().ToString(),
			FileName = "local.db",
			Reason = LocalReadFailure.AccessDenied
		};
		LocalDiscoveryInfo denied = new() { Locals = [], Unavailable = [file] };
		panel.Update(denied);
		Assert.That(panel.Warning(), Does.Contain("Access denied").And.Contain("local.db"));
		Assert.That(panel.CanVerifyLinksAndNames, Is.False);
		panel.Update(denied with { Unavailable = [file with { Reason = LocalReadFailure.InvalidOrIncompatible }] });
		Assert.That(panel.Warning(), Does.Contain("incompatible"));
		Assert.That(panel.CanVerifyLinksAndNames, Is.True);
	}

	[Test]
	public async Task OwnerCannotBeReboundAndFailedInitializationCanRetry()
	{
		await using AsyncServiceScope scope = _services.CreateAsyncScope();
		IMasterOwnerContext owner = scope.ServiceProvider.GetRequiredService<IMasterOwnerContext>();
		Assert.Throws<InvalidOperationException>(() => owner.GetOwnerKey());
		File.WriteAllText(Server, "Unavailable");
		Assert.CatchAsync<IOException>(() => owner.Authenticate(_owner));
		Assert.Throws<InvalidOperationException>(() => owner.GetOwnerKey());
		File.Delete(Server);
		Assert.That(await owner.Authenticate(_owner), Is.True);
		Assert.That(await owner.Authenticate(Guid.NewGuid().ToString()), Is.False);
		Assert.That(owner.GetOwnerKey(), Is.EqualTo(_owner));
		Assert.That(File.Exists(Path.Combine(Server, "registry.db")), Is.True);
		await using AsyncServiceScope next = _services.CreateAsyncScope();
		IMasterOwnerContext other = next.ServiceProvider.GetRequiredService<IMasterOwnerContext>();
		Assert.Throws<InvalidOperationException>(() => other.GetOwnerKey());
	}

	[Test]
	public async Task WrongAccountOrMissingCredentialsCannotAuthorizeMasterAccess()
	{
		await using AsyncServiceScope scope = _services.CreateAsyncScope();
		IMasterOwnerContext owner = scope.ServiceProvider.GetRequiredService<IMasterOwnerContext>();
		_tokens.AcquireAccessToken(_owner, Arg.Any<CancellationToken>()).Returns(Task.FromException<string>(new OwnerMismatchException("Wrong account")));
		Assert.That(await owner.Authenticate(_owner), Is.False);
		_tokens.AcquireAccessToken(_owner, Arg.Any<CancellationToken>()).Returns(Task.FromException<string>(new AuthenticationRequiredException("Sign in")));
		MasterRequestException? error = Assert.ThrowsAsync<MasterRequestException>(() => owner.Authenticate(_owner));
		Assert.That(error!.Reason, Is.EqualTo(SynchronizationStopReason.TokenMissing));
		Assert.Throws<InvalidOperationException>(() => owner.GetOwnerKey());
		Assert.That(Directory.Exists(Server), Is.False);
	}

	[Test]
	public async Task MasterCallsAuthenticateInFreshScopesAndKeepLinkOnCacheLoss()
	{
		string key = await Create("Home");
		await using AsyncServiceScope scope = _services.CreateAsyncScope();
		ILocalSetupService setup = scope.ServiceProvider.GetRequiredService<ILocalSetupService>();
		await setup.OpenLocal(key);
		await setup.CreateMaster(key, _owner);
		MasterInfo master = (await setup.GetMasters(_owner)).Single();
		Assert.That(master.MatchingLocal?.LocalDatasetKey, Is.EqualTo(key));
		_tokens.AcquireAccessToken(_owner, Arg.Any<CancellationToken>()).Returns(Task.FromException<string>(new AuthenticationRequiredException("Sign in")));
		await using AsyncServiceScope sync = _services.CreateAsyncScope();
		SynchronizeInfo result = await sync.ServiceProvider.GetRequiredService<ISynchronizationService>().Synchronize();
		Assert.That(result.Outcome, Is.EqualTo(SynchronizationOutcome.AuthorizationRequired));
		Assert.That((await setup.GetCurrentLocal())?.OwnerKey, Is.EqualTo(_owner));
	}

	[Test]
	public void SummaryIncludesNonzeroReceivedChangesAndMessages()
	{
		SyncReportInfo report = new();
		report.Items.Add(new SyncReportItemInfo { EntityType = SyncEntityType.Account, Updated = 2 });
		report.Items.Add(new SyncReportItemInfo { EntityType = SyncEntityType.Currency });
		SynchronizationResult latest = new()
		{
			LocalName = "Travel",
			InstalledRevision = 42,
			Result = new SynchronizeInfo { Outcome = SynchronizationOutcome.Complete, Checkpoint = SynchronizationCheckpoint.None },
			Report = report
		};
		Assert.That(latest.NeedsAttention, Is.False);
		report.Messages.Add("Conflict corrected");
		Assert.That(latest.NeedsAttention, Is.True);
		Assert.That(latest.Summary(), Does.Contain("2 updated").And.Contain("Conflict corrected").And.Not.Contain("Currency").And.Not.Contain("0 added"));
	}
}
