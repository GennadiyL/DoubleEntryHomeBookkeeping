using DataAccess.Contracts.Repositories;
using DataAccess.Core.Entities;

namespace DataAccess.Contracts;

public interface IAppUnitOfWork : IUnitOfWork, IAsyncDisposable
{
	/// <summary>
	/// Reads the stored schema version before loading version-dependent configuration.
	/// The caller checks compatibility. This read never creates or migrates a database.
	/// </summary>
	public Task<int> GetSchemaVersion(CancellationToken cancellationToken = default);

	public IAccountRepository AccountRepo { get; }

	public IAccountGroupRepository AccountGroupRepo { get; }

	public ICategoryRepository CategoryRepo { get; }

	public ICategoryGroupRepository CategoryGroupRepo { get; }

	public ICorrespondentRepository CorrespondentRepo { get; }

	public ICorrespondentGroupRepository CorrespondentGroupRepo { get; }

	public ICurrencyRepository CurrencyRepo { get; }

	public ICurrencyRateRepository CurrencyRateRepo { get; }


	public IReportRepository ReportRepo { get; }

	public IReportGroupRepository ReportGroupRepo { get; }

	public IProjectRepository ProjectRepo { get; }

	public IProjectGroupRepository ProjectGroupRepo { get; }

	public ITemplateRepository TemplateRepo { get; }

	public ITemplateEntryRepository TemplateEntryRepo { get; }

	public ITemplateGroupRepository TemplateGroupRepo { get; }

	public ITransactionRepository TransactionRepo { get; }

	public ITransactionEntryRepository TransactionEntryRepo { get; }

	public ISystemConfigRepository SystemConfigRepo { get; }

	public ILocalConfigRepository LocalConfigRepo { get; }
	
	public ILocalJsonRepository LocalJsonRepo { get; }
	
	public ILocalRegistrationRepository LocalRegistrationRepo { get; }

	public ILocalSyncBatchRepository LocalSyncBatchRepo { get; }
}
