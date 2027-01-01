using Business.Contracts.Services;
using Business.Contracts.Services.Currencies;
using Dehb.WinUi.Hosting;
using Dehb.WinUi.Synchronizations;
using Master.Contracts.Services.Security;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using NUnit.Framework;
using Security.Contracts.Authentication;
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
			["DataAccess:LocalDirectory"] = Path.Combine(_root.FullName, "Databases"),
			["fileStorage:Root"] = Server
		}).Build();
		ServiceCollection services = BusinessHost.ConfigureServices(configuration);
		_tokens = Substitute.For<IAccessTokenProvider>();
		_tokens.AcquireAccessToken(_owner, Arg.Any<CancellationToken>()).Returns("verified");
		services.AddSingleton(_tokens);
		_services = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
	}

	[TearDown]
	public async Task Cleanup()
	{
		await _services.DisposeAsync();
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
		Assert.That((await service.GetLocals()).Select(row => row.DisplayName), Is.EquivalentTo(new[] { "Family", "Travel" }));
		Assert.That(Directory.Exists(Server), Is.False);
		Assert.That(_tokens.ReceivedCalls(), Is.Empty);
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
