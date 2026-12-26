using Administration.DataAccess.Contracts;
using Administration.DataAccess.Contracts.Repositories;
using Administration.DataAccess.EntityFramework.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Administration.DataAccess.EntityFramework;

/// <summary>
/// Registers registry data access in the application container.
/// A provider module supplies the database options.
/// Each scope owns one context and one unit of work.
/// The unit creates and caches repositories using the registered factories.
/// Reads use detached entities.
/// No database is created during registration.
/// SQLite bookkeeping registrations remain independent.
/// </summary>
public static class AdministrationEntityFrameworkDiConfiguration
{
	public static void AddAdministrationEntityFrameworkModule(this IServiceCollection services, Action<DbContextOptionsBuilder> configure)
	{
		services.AddScoped<IAdministrationUnitOfWork>(provider =>
		{
			DbContextOptionsBuilder<AdministrationDbContext> options = new();
			configure(options);
			return new AdministrationUnitOfWork(new AdministrationDbContext(options.Options), provider);
		});
		services.AddSingleton<Func<AdministrationDbContext, IOwnerRepository>>(context => new OwnerRepository(context));
		services.AddSingleton<Func<AdministrationDbContext, IMasterRepository>>(context => new MasterRepository(context));
		services.AddSingleton<Func<AdministrationDbContext, IDeletedMasterRepository>>(context => new DeletedMasterRepository(context));
	}
}
