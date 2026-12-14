using Business.Models.Entities;
using Microsoft.EntityFrameworkCore;
using DataAccess.Contracts.Repositories;
using DataAccess.EntityFramework.Repositories.Base;

namespace DataAccess.EntityFramework.Repositories;

internal sealed class TemplateRepository : ElementRepository<TemplateGroup, Template>, ITemplateRepository
{
	public TemplateRepository(AppDbContext context) : base(context)
	{
	}

	public override async Task<ICollection<Template>> GetChanges(CancellationToken cancellationToken = default) =>
		await Changes
			.Include(entity => entity.Entries.OrderBy(entry => entry.Position))
			.ToListAsync(cancellationToken);
}
