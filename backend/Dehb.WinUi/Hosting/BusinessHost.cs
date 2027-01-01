using Adapter.WinUi;
using Administration.DataAccess.EntityFramework;
using Business.Models.Enums;
using Master.Contracts.Services.Security;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Synchronization.Contracts.Services.Diagnostics;
using Business.Models.Constants;
using Business.Impl;
using DataAccess.Contracts;
using DataAccess.EntityFramework.SqLite;
using Business.Models.Entities.Config;
using DataAccess.Core.Entities;
using Messaging.InProcessBus;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Shared.Impl;
using Shared.Contracts;
using Master.Impl;
using Synchronization.Impl;
using Reporting.Impl;
using Synchronization.Contracts.Services;
using Synchronization.Contracts.Services.Synchronizations;

namespace Dehb.WinUi.Hosting;

internal sealed partial class BusinessHost : IDisposable
{
	private readonly ISharedContext _sharedContext;
	private readonly ServiceProvider _services;
	public BusinessHost(ISharedContext sharedContext)
	{
		_sharedContext = sharedContext;
		IConfigurationRoot configuration = new ConfigurationBuilder().SetBasePath(AppContext.BaseDirectory)
			.AddJsonFile("appsettings.json", false).Build();
		ServiceCollection services = ConfigureServices(configuration, sharedContext.LogService);
		_services = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });
	}

	internal static ServiceCollection ConfigureServices(IConfiguration configuration, ILogService logService)
	{
		string directory = Path.GetFullPath(configuration[StorageValues.LocalDirectoryConfigurationKey]!, AppContext.BaseDirectory);
		configuration[StorageValues.LocalDirectoryConfigurationKey] = directory;
		string root = Path.GetFullPath(configuration["fileStorage:Root"]!, AppContext.BaseDirectory);
		configuration["fileStorage:Root"] = root;
		SqliteConnectionStringBuilder registry = new() { DataSource = Path.Combine(root, "registry.db"), Pooling = false };
		ServiceCollection services = new();
		services.AddLogging();
		services.AddSingleton<IConfiguration>(configuration);
		services.AddSharedModule();
		services.Replace(ServiceDescriptor.Singleton(logService));
		services.AddAdapterWinUiModule();
		services.AddBusinessModule();
		services.AddEntityFrameworkSqLiteModule();
		services.AddAdministrationEntityFrameworkModule(options => options.UseSqlite(registry.ConnectionString));
		services.AddSingleton<LocalMasterRegistry>();
		services.AddScoped<IMasterOwnerContext, LocalMasterOwnerContext>();
		services.AddMasterModule();
		services.AddMasterAdministration();
		services.AddDatabaseSynchronization();
		services.AddReportingModule();
		services.AddLocalDatabaseMasterAdapter();
		services.AddMessagingInProcessBusModule();
		return services;
	}

	public Task CallAsync<TS>(Func<TS, Task> operation) where TS : notnull => CallAsync<TS, bool>(async service =>
	{
		await operation(service).ConfigureAwait(false);
		return true;
	});

	public SyncTrigger ReadSyncTrigger() => Call<IUnitOfWorkFactory, SyncTrigger>(async factory =>
		(await factory.CreateLocal().LocalConfigRepo.GetAll().ConfigureAwait(false)).Single().SyncTrigger);

	public Task<SyncReportInfo?> ReadLatestReport() => CallAsync<IServiceProvider, SyncReportInfo?>(provider =>
		provider.GetService<IDiagnosticsService>()?.GetLatestSyncReport() ?? Task.FromResult<SyncReportInfo?>(null));

	public T Call<TS, T>(Func<TS, Task<T>> operation) where TS : notnull
	{
		using IServiceScope scope = _services.CreateScope();
		SynchronizationContext? previous = SynchronizationContext.Current;
		try
		{
			SynchronizationContext.SetSynchronizationContext(null);
			return operation(scope.ServiceProvider.GetRequiredService<TS>()).GetAwaiter().GetResult();
		}
		finally { SynchronizationContext.SetSynchronizationContext(previous); }
	}

	public ISharedContext SharedContext => _sharedContext;

	public Task<T> CallAsync<TS, T>(Func<TS, Task<T>> operation) where TS : notnull => Task.Run(async () =>
	{
		await using AsyncServiceScope scope = _services.CreateAsyncScope();
		return await operation(scope.ServiceProvider.GetRequiredService<TS>()).ConfigureAwait(false);
	});

	public void Call<TS>(Func<TS, Task> operation) where TS : notnull => Call<TS, bool>(async service =>
	{
		await operation(service).ConfigureAwait(false);
		return true;
	});

	public Task<SynchronizeInfo> Synchronize(IProgress<SynchronizationStage> progress, CancellationToken cancellationToken) => Task.Run(async () =>
	{
		await using AsyncServiceScope scope = _services.CreateAsyncScope();
		ISynchronizationService service = scope.ServiceProvider.GetRequiredService<ISynchronizationService>();
		return await service.Synchronize(progress, cancellationToken).ConfigureAwait(false);
	});

	public long ReadInstalledRevision() => Call<IUnitOfWorkFactory, long>(async factory =>
		(await factory.CreateLocal().SystemConfigRepo.GetAll().ConfigureAwait(false)).Single().CurrentRevision);

	public SystemConfig ReadSettings() => Call<IUnitOfWorkFactory, SystemConfig>(async factory =>
	{
		SystemConfig settings = (await factory.CreateLocal().SystemConfigRepo.GetAll().ConfigureAwait(false)).Single();
		if (settings.BaseCurrencyId == Guid.Empty || settings.AmountPrecision is < 0 or > AppValues.MaxPrecision || settings.RatePrecision is < 0 or > AppValues.MaxPrecision)
		{
			throw new InvalidDataException("Invalid database precision settings.");
		}
		return new SystemConfig
		{
			OwnerKey = settings.OwnerKey,
			MasterDatasetKey = settings.MasterDatasetKey,
			BaseCurrencyId = settings.BaseCurrencyId,
			CurrentRevision = settings.CurrentRevision,
			AmountPrecision = settings.AmountPrecision,
			RatePrecision = settings.RatePrecision
		};
	});
	public T Atomic<TS, T>(Func<TS, Task<T>> operation) where TS : notnull => Call<IServiceProvider, T>(async provider =>
	{
		ILocalUnitOfWork unit = provider.GetRequiredService<IUnitOfWorkFactory>().CreateLocal();
		await using IUnitOfWorkTransaction transaction = await unit.BeginTransaction().ConfigureAwait(false);
		try
		{
			T result = await operation(provider.GetRequiredService<TS>()).ConfigureAwait(false);
			await unit.CommitTransaction(transaction).ConfigureAwait(false);
			return result;
		}
		catch { await unit.RollbackTransaction(transaction).ConfigureAwait(false); throw; }
	});
	public void Dispose() => _services.Dispose();
}
