using DataAccess.Contracts.Dtos.Reporting;
using DataAccess.Contracts.Repositories;
using DataAccess.Core.Behaviors;
using DataAccess.EntityFramework.Repositories.Base;
using DataAccess.EntityFramework.Models;
using Microsoft.EntityFrameworkCore;
using AccountEntity = Business.Models.Entities.Account;
using AccountGroupEntity = Business.Models.Entities.AccountGroup;

namespace DataAccess.EntityFramework.Repositories;

internal sealed class AccountRepository : ElementRepository<AccountGroupEntity, AccountEntity, Account>, IAccountRepository
{
	public AccountRepository(AppDbContext context, IMapper mapper) : base(context, mapper)
	{
	}

	public Task<List<Guid>> GetIdsByClassifications(
		ICollection<Guid?>? categoryIds,
		ICollection<Guid?>? correspondentIds,
		ICollection<Guid?>? projectIds,
		CancellationToken cancellationToken = default) =>
		FilterClassifications(
			categoryIds,
			correspondentIds,
			projectIds).Select(account => account.Id).ToListAsync(cancellationToken);

	public Task<List<ReportAccountInfo>> GetForReport(
		ICollection<Guid?>? categoryIds,
		ICollection<Guid?>? correspondentIds,
		ICollection<Guid?>? projectIds,
		CancellationToken cancellationToken = default) =>
		FilterClassifications(
			categoryIds,
			correspondentIds,
			projectIds).Select(account => new ReportAccountInfo
			{
				AccountId = account.Id, CurrencyId = account.CurrencyId,
				CategoryId = account.CategoryId, CorrespondentId = account.CorrespondentId, ProjectId = account.ProjectId
			}).ToListAsync(cancellationToken);

	private IQueryable<Account> FilterClassifications(
		ICollection<Guid?>? categoryIds,
		ICollection<Guid?>? correspondentIds,
		ICollection<Guid?>? projectIds)
	{
		IQueryable<Account> result = Entities.AsNoTracking().Where(account => account.DeleteRevision == null);
		if (categoryIds is not null)
		{
			result = result.Where(account => categoryIds.Contains(account.CategoryId));
		}
		if (correspondentIds is not null)
		{
			result = result.Where(account => correspondentIds.Contains(account.CorrespondentId));
		}
		if (projectIds is not null)
		{
			result = result.Where(account => projectIds.Contains(account.ProjectId));
		}
		return result;
	}

	public async Task<ICollection<AccountEntity>> GetByCategoryId(Guid categoryId, CancellationToken cancellationToken = default)
	{
		List<Account> accounts = await Entities.AsNoTracking()
			.Where(account => account.CategoryId == categoryId).ToListAsync(cancellationToken);
		return Mapper.Map<Account, AccountEntity>(accounts);
	}

	public async Task<ICollection<AccountEntity>> GetByCorrespondentId(Guid correspondentId, CancellationToken cancellationToken = default)
	{
		List<Account> accounts = await Entities.AsNoTracking()
			.Where(account => account.CorrespondentId == correspondentId).ToListAsync(cancellationToken);
		return Mapper.Map<Account, AccountEntity>(accounts);
	}

	public async Task<ICollection<AccountEntity>> GetByProjectId(Guid projectId, CancellationToken cancellationToken = default)
	{
		List<Account> accounts = await Entities.AsNoTracking()
			.Where(account => account.ProjectId == projectId).ToListAsync(cancellationToken);
		return Mapper.Map<Account, AccountEntity>(accounts);
	}

	public Task<bool> HasByCurrencyId(Guid currencyId, CancellationToken cancellationToken = default) =>
		Entities.AsNoTracking().AnyAsync(account => account.CurrencyId == currencyId, cancellationToken);
}
