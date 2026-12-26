using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Administration.DataAccess.EntityFramework.AzureSql;

/// <summary>
/// Configures the administration registry for Azure SQL Database.
/// The host supplies the database connection string.
/// Entity mapping and repository registration belong to the shared EF module.
/// Scoped units use explicit application transactions.
/// The provider does not retry individual transaction statements.
/// This registration performs no schema initialization.
/// Business snapshots continue to use their separate SQLite provider.
/// </summary>
public static class AdministrationAzureSqlDiConfiguration
{
	public static void AddAdministrationAzureSqlModule(this IServiceCollection services, string connectionString)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);
		services.AddAdministrationEntityFrameworkModule(options => options.UseSqlServer(connectionString));
	}
}
