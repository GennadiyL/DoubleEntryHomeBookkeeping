using DataAccess.EntityFramework.Contracts;
using Microsoft.EntityFrameworkCore.Infrastructure;
using DataAccess.Contracts;
using DataAccess.Contracts.Repositories;
using DataAccess.EntityFramework.Repositories;
using Microsoft.Extensions.DependencyInjection;

namespace DataAccess.EntityFramework;

/// <summary>
/// Registers shared EF repository factories for all database roles.
/// Each unit creates repositories bound to its own AppDbContext.
/// Repository delegates receive the context selected by the unit of work.
/// Existing unkeyed repository consumers resolve Local.
/// Master registrations never replace these Local aliases.
/// Provider modules register concrete units of work, contexts and connection options.
/// No service provider or nested container is built during registration.
/// </summary>
public static class EntityFrameworkDiConfiguration
{
	public static void AddEntityFrameworkModule(this IServiceCollection services)
	{
		AddRepositories(services);
	}

	private static void AddRepositories(IServiceCollection services)
	{
		AddRepository<IAccountRepository>(services, context => new AccountRepository(context));
		AddRepository<IAccountGroupRepository>(services, context => new AccountGroupRepository(context));
		AddRepository<ICategoryRepository>(services, context => new CategoryRepository(context));
		AddRepository<ICategoryGroupRepository>(services, context => new CategoryGroupRepository(context));
		AddRepository<ICorrespondentRepository>(services, context => new CorrespondentRepository(context));
		AddRepository<ICorrespondentGroupRepository>(services, context => new CorrespondentGroupRepository(context));
		AddRepository<ICurrencyRepository>(services, context => new CurrencyRepository(context));
		AddRepository<ICurrencyRateRepository>(services, context => new CurrencyRateRepository(context));
		AddRepository<IProjectRepository>(services, context => new ProjectRepository(context));
		AddRepository<IReportRepository>(services, context => new ReportRepository(context));
		AddRepository<IReportGroupRepository>(services, context => new ReportGroupRepository(context));
		AddRepository<IProjectGroupRepository>(services, context => new ProjectGroupRepository(context));
		AddRepository<ITemplateRepository>(services, context => new TemplateRepository(context));
		AddRepository<ITemplateEntryRepository>(services, context => new TemplateEntryRepository(context));
		AddRepository<ITemplateGroupRepository>(services, context => new TemplateGroupRepository(context));
		AddRepository<ITransactionRepository>(services, context => new TransactionRepository(context));
		AddRepository<ITransactionEntryRepository>(services, context => new TransactionEntryRepository(context));
		AddRepository<ISystemConfigRepository>(services, context => new SystemConfigRepository(context));
		AddRepository<ILocalJsonRepository>(services, context => new LocalJsonRepository(context));
		AddRepository<ILocalConfigRepository>(services, context => new LocalConfigRepository(context));
		AddRepository<ILocalRegistrationRepository>(services, context => new LocalRegistrationRepository(context));
		AddRepository<ILocalSyncBatchRepository>(services, context => new LocalSyncBatchRepository(context));
	}

	private static void AddRepository<TRepository>(
		IServiceCollection services,
		Func<AppDbContext, TRepository> factory)
		where TRepository : class
	{
		services.AddSingleton(factory);
		services.AddScoped<TRepository>(provider =>
			factory(
				(AppDbContext)((IEntityFrameworkUnitOfWork)provider
					.GetRequiredService<IUnitOfWorkFactory>().CreateLocal())
				.Database.GetService<ICurrentDbContext>().Context));
	}
}
