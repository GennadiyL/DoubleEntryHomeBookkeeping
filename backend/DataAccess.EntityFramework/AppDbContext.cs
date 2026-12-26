using Business.Models.Entities;
using Business.Models.Entities.Config;
using Business.Models.Entities.Reporting;
using Business.Models.Entities.Synchronizations;
using Microsoft.EntityFrameworkCore;

namespace DataAccess.EntityFramework;

public abstract class AppDbContext : DbContext
{
	protected AppDbContext(DbContextOptions options) : base(options)
	{
	}

	public abstract IQueryable<int> SchemaVersion { get; }

	internal DbSet<Account> Accounts => Set<Account>();
	internal DbSet<AccountGroup> AccountGroups => Set<AccountGroup>();
	internal DbSet<Category> Categories => Set<Category>();
	internal DbSet<CategoryGroup> CategoryGroups => Set<CategoryGroup>();
	internal DbSet<Correspondent> Correspondents => Set<Correspondent>();
	internal DbSet<CorrespondentGroup> CorrespondentGroups => Set<CorrespondentGroup>();
	internal DbSet<Currency> Currencies => Set<Currency>();
	internal DbSet<CurrencyRate> CurrencyRates => Set<CurrencyRate>();
	internal DbSet<Report> Reports => Set<Report>();
	internal DbSet<ReportGroup> ReportGroups => Set<ReportGroup>();
	internal DbSet<Project> Projects => Set<Project>();
	internal DbSet<ProjectGroup> ProjectGroups => Set<ProjectGroup>();
	internal DbSet<Template> Templates => Set<Template>();
	internal DbSet<TemplateEntry> TemplateEntries => Set<TemplateEntry>();
	internal DbSet<TemplateGroup> TemplateGroups => Set<TemplateGroup>();
	internal DbSet<Transaction> Transactions => Set<Transaction>();
	internal DbSet<TransactionEntry> TransactionEntries => Set<TransactionEntry>();
	internal DbSet<SystemConfig> SystemConfigs => Set<SystemConfig>();
	internal DbSet<LocalJson> LocalJsons => Set<LocalJson>();
	internal DbSet<LocalConfig> LocalConfigs => Set<LocalConfig>();
	internal DbSet<LocalRegistration> LocalRegistrations => Set<LocalRegistration>();
	internal DbSet<LocalSyncBatch> LocalSyncBatches => Set<LocalSyncBatch>();
}
