using Azure.Core;
using Azure.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Shared.Azure.Logging;
using Shared.Azure.Storage;
using Shared.Contracts;
using Shared.Contracts.Storage;

namespace Shared.Azure;

/// <summary>
/// Registers Azure storage, locks and logging selected by the executable host.
/// Hosts can opt into worker logging independently of Blob Storage.
/// Register after AddSharedModule to replace the Local factory.
/// The host supplies IConfiguration loaded from appsettings.json and any overrides.
/// DefaultAzureCredential is reused unless the host registers another TokenCredential.
/// Factories create processors with their configured container clients.
/// Registration performs no network access or container creation.
/// </summary>
public static class SharedAzureDiConfiguration
{
	public static void AddAzureLogging(this IServiceCollection services)
	{
		services.Replace(ServiceDescriptor.Singleton<ILogService, AzureLogService>());
	}

	public static void AddSharedAzureModule(this IServiceCollection services)
	{
		services.TryAddSingleton(TimeProvider.System);
		services.AddScoped<IStorageLockFactory>(provider => new BlobStorageLockFactory(
			provider.GetRequiredService<ISharedContext>(), provider.GetRequiredService<IConfiguration>(),
			provider.GetRequiredService<TokenCredential>(), provider.GetRequiredService<TimeProvider>()));
		services.TryAddSingleton<TokenCredential>(_ => new DefaultAzureCredential());
		services.AddScoped<IStorageProcessorFactory>(provider => new BlobStorageProcessorFactory(
			provider.GetRequiredService<IConfiguration>(),
			provider.GetRequiredService<TokenCredential>()));
	}
}
