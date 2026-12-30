using Administration.DataAccess.EntityFramework.AzureSql;
using DataAccess.EntityFramework.SqLite;
using Master.Impl;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Shared.Azure;
using Shared.Impl;

namespace Master.Azure;

/// <summary>
/// Composes the Azure Functions host for the Master domain.
/// Azure SQL stores the shared Owner and publication registry.
/// SQLite processes individual bookkeeping databases in temporary directories.
/// Blob Storage provides persistent datasets and exclusive Owner leases.
/// The authentication middleware supplies the scoped caller.
/// Registration requires the registry configuration without opening a connection.
/// Database provisioning remains independent of application startup.
/// </summary>
internal static class AzureMasterDiConfiguration
{
	public static void AddAzureMaster(this IServiceCollection services, IConfiguration configuration)
	{
		string? registry = configuration.GetConnectionString("Administration");
		if (string.IsNullOrWhiteSpace(registry))
		{
			throw new InvalidOperationException("Missing ConnectionStrings:Administration.");
		}

		services.AddSharedModule();
		services.AddSharedAzureModule();
		services.AddAzureLogging();
		services.AddEntityFrameworkSqLiteModule();
		services.AddAdministrationAzureSqlModule(registry);
		services.AddMasterModule();
		services.AddMasterAdministration();
	}
}
