using Administration.DataAccess.Contracts;
using Administration.DataAccess.EntityFramework;
using Business.Contracts.Services;
using Business.Contracts.Services.Currencies;
using Business.Impl;
using Business.Models.Constants;
using DataAccess.Contracts.Commands;
using DataAccess.Core.EntityFramework.Contracts;
using DataAccess.EntityFramework.SqLite;
using Master.Contracts.Services;
using Master.Contracts.Services.Security;
using Master.Impl;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using NUnit.Framework;
using Shared.Contracts;
using Shared.Contracts.Storage;
using Shared.Impl;
using Synchronization.Contracts.Adapters;
using Synchronization.Contracts.Services;
using Synchronization.Contracts.Services.LocalSetups;
using Synchronization.Impl;
using Synchronization.Impl.Adapters;

namespace UnitTests.EntityFramework.SqLite.Synchronization;

/// <summary>
/// Creates a private SQLite registry, shared storage root and independent Local clients.
/// The authenticated server uses the production Master and administration modules.
/// A forwarding adapter permits failures at a specific request boundary.
/// Each test starts with one Owner identity and a controllable UTC clock.
/// Clients store keyed databases separately and use the offline currency catalog.
/// Administrative operations are resolved in a new scope per call.
/// Teardown disposes the server before deleting the test directory.
/// </summary>
public abstract class DatabaseWorkflowTestsBase
{
	protected DirectoryInfo _root { get; private set; } = null!;
	protected string _owner { get; set; } = null!;
	protected DateTime _now { get; set; }
	protected ServiceProvider _server { get; private set; } = null!;
	protected IMasterAdapter _remote { get; private set; } = null!;
	protected string Server => Path.Combine(_root.FullName, "server");

	private ServiceCollection Modules(string client)
	{
		IConfiguration config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
		{
			[StorageValues.LocalDirectoryConfigurationKey] = Path.Combine(_root.FullName, client, "Databases"),
			["fileStorage:Root"] = Server
		}).Build();
		ServiceCollection services = new();
		services.AddSingleton(config);
		services.AddSharedModule();
		IDateTimeService clock = Substitute.For<IDateTimeService>();
		clock.UtcNow.Returns(_ => _now);
		services.AddSingleton(clock);
		services.AddEntityFrameworkSqLiteModule();
		return services;
	}

	protected ServiceProvider Client(string name) => Client(name, null);

	protected ServiceProvider Client(string name, ICreateBackupCommand? backup)
	{
		ServiceCollection services = Modules(name);
		services.AddSingleton(_remote);
		if (backup is not null)
		{
			services.AddSingleton(backup);
		}
		services.AddCurrencyCatalog();
		services.AddDatabaseSynchronization();
		return services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
	}

	[SetUp]
	public async Task Initialize()
	{
		_root = Directory.CreateTempSubdirectory("databases-");
		Directory.CreateDirectory(Server);
		_now = DateTime.UtcNow;
		_owner = Guid.NewGuid().ToString();
		_server = ServerProvider(null, null);
		await using AsyncServiceScope scope = _server.CreateAsyncScope();
		IAdministrationUnitOfWork unit = scope.ServiceProvider.GetRequiredService<IAdministrationUnitOfWork>();
		await ((IEntityFrameworkUnitOfWork)unit).Database.EnsureCreatedAsync();
		_remote = Substitute.ForTypeForwardingTo<IMasterAdapter, LocalMasterAdapter>(_server.GetRequiredService<IServiceScopeFactory>());
	}

	protected ServiceProvider ServerProvider(IStorageLockFactory? locks, IInterceptor? interceptor)
	{
		ServiceCollection services = Modules("host");
		if (locks is not null)
		{
			services.AddSingleton(locks);
		}
		IMasterOwnerContext caller = Substitute.For<IMasterOwnerContext>();
		caller.Authenticate(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(call => call.Arg<string>() == _owner);
		caller.GetOwnerKey().Returns(_ => _owner);
		services.AddSingleton(caller);
		services.AddMasterModule();
		services.AddMasterAdministration();
		services.AddLocalDatabaseMasterAdapter();
		services.AddAdministrationEntityFrameworkModule(options =>
		{
			options.UseSqlite($"Data Source={Path.Combine(_root.FullName, "registry.db")};Pooling=False");
			if (interceptor is not null)
			{
				options.AddInterceptors(interceptor);
			}
		});
		return services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
	}

	protected async Task<T> Admin<T>(Func<IMasterAdministrationService, Task<T>> run)
	{
		await using AsyncServiceScope scope = _server.CreateAsyncScope();
		return await run(scope.ServiceProvider.GetRequiredService<IMasterAdministrationService>());
	}

	[TearDown]
	public async Task Cleanup()
	{
		await _server.DisposeAsync();
		_root.Delete(true);
	}

	protected static async Task<string> Create(IServiceProvider services, string name)
	{
		IReadOnlyList<CurrencyProfile> currencies = await services.GetRequiredService<ICurrencyCatalogService>().GetAll();
		return await services.GetRequiredService<ILocalSetupService>().CreateLocal(new CreateLocalParam
		{
			DisplayName = name, BaseCurrencyId = currencies.Single(c => c.Code == "EUR").Id
		});
	}
}
