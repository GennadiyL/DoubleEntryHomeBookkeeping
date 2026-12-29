using DataAccess.Contracts;
using DataAccess.Contracts.Commands;
using DataAccess.EntityFramework.SqLite.Commands;
using Microsoft.Extensions.DependencyInjection;

namespace DataAccess.EntityFramework.SqLite;

/// <summary>
/// Composes SQLite data access for all database roles.
/// The host supplies IConfiguration. Local paths are resolved only for Local and Candidate.
/// All factory contexts open existing databases in read-write mode.
/// Local, Master and snapshot units use the same connection setup.
/// Each API dependency scope owns one caching factory instance.
/// Each cached unit receives one directly constructed common context.
/// Repository creation delegates use the current scoped service provider.
/// AddEntityFrameworkSqLiteModule registers the factory and SQLite commands.
/// Registration does not create, initialize or replace database files.
/// </summary>
public static class EntityFrameworkSqLiteDiConfiguration
{
	public static void AddEntityFrameworkSqLiteModule(this IServiceCollection services)
	{
		services.AddScoped<IDatabaseFiles, DatabaseFiles>();
		services.AddScoped<ILocalSettings, LocalSettings>();
		services.AddScoped<IResetSynchronizationCommand, ResetSynchronizationCommand>();
		services.AddScoped<IPurgeDeletedCommand, PurgeDeletedCommand>();
		services.AddScoped<IUnitOfWorkFactory, UnitOfWorkFactory>();
		services.AddScoped<ICreateBackupCommand, CreateBackupCommand>();
		services.AddScoped<ICreateSnapshotCommand, CreateSnapshotCommand>();
		services.AddScoped<ICleanDataFilesCommand, CleanDataFilesCommand>();
		services.AddScoped<IPrepareCandidateCommand, PrepareCandidateCommand>();
		services.AddScoped<IValidateCandidateCommand, ValidateCandidateCommand>();
		services.AddScoped<IInstallCandidateCommand, InstallCandidateCommand>();
		services.AddScoped<ICumulativeAmountCommand, CumulativeAmountCommand>();
		services.AddEntityFrameworkModule();
	}
}
