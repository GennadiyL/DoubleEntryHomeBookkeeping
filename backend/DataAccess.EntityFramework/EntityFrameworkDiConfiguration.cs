using DataAccess.Contracts.Repositories;
using DataAccess.EntityFramework.Repositories;
using Microsoft.Extensions.DependencyInjection;

namespace DataAccess.EntityFramework;

/// <summary>
/// Registers shared EF repository factories for all database roles.
/// Each unit creates repositories bound to its own AppDbContext.
/// Repository delegates receive the context selected by the unit of work.
/// Repository instances are available through the selected unit of work.
/// Provider modules register concrete units of work, contexts and connection options.
/// No service provider or nested container is built during registration.
/// </summary>
public static class EntityFrameworkDiConfiguration
{
	public static void AddEntityFrameworkModule(this IServiceCollection services)
	{
		services.AddSingleton<Func<AppDbContext, IAccountRepository>>(context => new AccountRepository(context));
		services.AddSingleton<Func<AppDbContext, IAccountGroupRepository>>(context => new AccountGroupRepository(context));
		services.AddSingleton<Func<AppDbContext, ICategoryRepository>>(context => new CategoryRepository(context));
		services.AddSingleton<Func<AppDbContext, ICategoryGroupRepository>>(context => new CategoryGroupRepository(context));
		services.AddSingleton<Func<AppDbContext, ICorrespondentRepository>>(context => new CorrespondentRepository(context));
		services.AddSingleton<Func<AppDbContext, ICorrespondentGroupRepository>>(context => new CorrespondentGroupRepository(context));
		services.AddSingleton<Func<AppDbContext, ICurrencyRepository>>(context => new CurrencyRepository(context));
		services.AddSingleton<Func<AppDbContext, ICurrencyRateRepository>>(context => new CurrencyRateRepository(context));
		services.AddSingleton<Func<AppDbContext, IProjectRepository>>(context => new ProjectRepository(context));
		services.AddSingleton<Func<AppDbContext, IReportRepository>>(context => new ReportRepository(context));
		services.AddSingleton<Func<AppDbContext, IReportGroupRepository>>(context => new ReportGroupRepository(context));
		services.AddSingleton<Func<AppDbContext, IProjectGroupRepository>>(context => new ProjectGroupRepository(context));
		services.AddSingleton<Func<AppDbContext, ITemplateRepository>>(context => new TemplateRepository(context));
		services.AddSingleton<Func<AppDbContext, ITemplateEntryRepository>>(context => new TemplateEntryRepository(context));
		services.AddSingleton<Func<AppDbContext, ITemplateGroupRepository>>(context => new TemplateGroupRepository(context));
		services.AddSingleton<Func<AppDbContext, ITransactionRepository>>(context => new TransactionRepository(context));
		services.AddSingleton<Func<AppDbContext, ITransactionEntryRepository>>(context => new TransactionEntryRepository(context));
		services.AddSingleton<Func<AppDbContext, ISystemConfigRepository>>(context => new SystemConfigRepository(context));
		services.AddSingleton<Func<AppDbContext, ILocalJsonRepository>>(context => new LocalJsonRepository(context));
		services.AddSingleton<Func<AppDbContext, ILocalConfigRepository>>(context => new LocalConfigRepository(context));
		services.AddSingleton<Func<AppDbContext, ILocalRegistrationRepository>>(context => new LocalRegistrationRepository(context));
		services.AddSingleton<Func<AppDbContext, ILocalSyncBatchRepository>>(context => new LocalSyncBatchRepository(context));
	}
}
