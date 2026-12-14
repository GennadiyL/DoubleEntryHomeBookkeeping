using Business.Models.Entities;
using DataAccess.Contracts.Repositories;
using DataAccess.Core.EntityFramework.Behaviors;
using Microsoft.EntityFrameworkCore;

namespace DataAccess.EntityFramework.Repositories;

internal sealed class TemplateEntryRepository : Repository<AppDbContext, TemplateEntry>, ITemplateEntryRepository
{
	public TemplateEntryRepository(AppDbContext context) : base(context)
	{
	}

	public async Task<ICollection<TemplateEntry>> GetByAccountId(Guid accountId, CancellationToken cancellationToken = default) =>
		await Entities.AsNoTracking()
			.Where(entry => entry.AccountId == accountId).ToListAsync(cancellationToken);

	public async Task<ICollection<TemplateEntry>> GetByTemplateId(Guid templateId, CancellationToken cancellationToken = default) =>
		await Entities.AsNoTracking()
			.Where(entry => entry.TemplateId == templateId).ToListAsync(cancellationToken);

	public Task RemoveRange(IEnumerable<TemplateEntry> entries, CancellationToken cancellationToken = default)
	{
		cancellationToken.ThrowIfCancellationRequested();
		foreach (TemplateEntry entry in entries)
		{
			Context.Entry(entry).State = EntityState.Deleted;
		}
		return Task.CompletedTask;
	}
}
