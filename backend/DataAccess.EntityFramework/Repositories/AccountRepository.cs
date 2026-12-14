using Business.Models.Entities;
using DataAccess.Contracts.Dtos.Reporting;
using DataAccess.Contracts.Repositories;
using DataAccess.EntityFramework.Repositories.Base;
using Microsoft.EntityFrameworkCore;

namespace DataAccess.EntityFramework.Repositories;

internal sealed class AccountRepository : ElementRepository<AccountGroup, Account>, IAccountRepository
{
	public AccountRepository(AppDbContext context) : base(context)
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

	public async Task<ICollection<Account>> GetByCategoryId(Guid categoryId, CancellationToken cancellationToken = default) =>
		await Entities.AsNoTracking()
			.Where(account => account.CategoryId == categoryId).ToListAsync(cancellationToken);

	public async Task<ICollection<Account>> GetByCorrespondentId(Guid correspondentId, CancellationToken cancellationToken = default) =>
		await Entities.AsNoTracking()
			.Where(account => account.CorrespondentId == correspondentId).ToListAsync(cancellationToken);

	public async Task<ICollection<Account>> GetByProjectId(Guid projectId, CancellationToken cancellationToken = default) =>
		await Entities.AsNoTracking()
			.Where(account => account.ProjectId == projectId).ToListAsync(cancellationToken);

	public Task<bool> HasByCurrencyId(Guid currencyId, CancellationToken cancellationToken = default) =>
		Entities.AsNoTracking().AnyAsync(account => account.CurrencyId == currencyId, cancellationToken);
}
