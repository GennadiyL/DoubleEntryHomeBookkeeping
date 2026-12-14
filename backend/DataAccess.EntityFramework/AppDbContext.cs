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

	internal DbSet<Account> Accounts { get; set; } = null!;
	internal DbSet<AccountGroup> AccountGroups { get; set; } = null!;
	internal DbSet<Category> Categories { get; set; } = null!;
	internal DbSet<CategoryGroup> CategoryGroups { get; set; } = null!;
	internal DbSet<Correspondent> Correspondents { get; set; } = null!;
	internal DbSet<CorrespondentGroup> CorrespondentGroups { get; set; } = null!;
	internal DbSet<Currency> Currencies { get; set; } = null!;
	internal DbSet<CurrencyRate> CurrencyRates { get; set; } = null!;
	internal DbSet<Report> Reports { get; set; } = null!;
	internal DbSet<ReportGroup> ReportGroups { get; set; } = null!;
	internal DbSet<Project> Projects { get; set; } = null!;
	internal DbSet<ProjectGroup> ProjectGroups { get; set; } = null!;
	internal DbSet<Template> Templates { get; set; } = null!;
	internal DbSet<TemplateEntry> TemplateEntries { get; set; } = null!;
	internal DbSet<TemplateGroup> TemplateGroups { get; set; } = null!;
	internal DbSet<Transaction> Transactions { get; set; } = null!;
	internal DbSet<TransactionEntry> TransactionEntries { get; set; } = null!;
	internal DbSet<SystemConfig> SystemConfigs { get; set; } = null!;
	internal DbSet<LocalJson> LocalJsons { get; set; } = null!;
	internal DbSet<LocalConfig> LocalConfigs { get; set; } = null!;
	internal DbSet<LocalRegistration> LocalRegistrations { get; set; } = null!;
	internal DbSet<LocalSyncBatch> LocalSyncBatches { get; set; } = null!;
}
