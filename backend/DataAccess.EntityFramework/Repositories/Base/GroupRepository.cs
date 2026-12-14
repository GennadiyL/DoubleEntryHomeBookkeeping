using Business.Models.Entities.Interfaces;
using DataAccess.Contracts.Repositories.Base;
using Microsoft.EntityFrameworkCore;

namespace DataAccess.EntityFramework.Repositories.Base;

internal abstract class GroupRepository<TGroup, TElement> : TrackedRepository<TGroup>, IGroupRepository<TGroup, TElement>
	where TGroup : class, IGroupEntity<TGroup, TElement>, ITrackedEntity
	where TElement : class, IElementEntity<TGroup, TElement>
{
	public GroupRepository(AppDbContext context) : base(context)
	{
	}

	public async Task<List<(Guid Id, Guid ParentId)>> GetHierarchy(CancellationToken cancellationToken = default)
	{
		var groups = await Entities.AsNoTracking()
			.Where(entity => entity.DeleteRevision == null)
			.Select(entity => new { entity.Id, entity.ParentId })
			.ToListAsync(cancellationToken);
		return groups.Select(group => (group.Id, group.ParentId)).ToList();
	}

	public Task<ICollection<TGroup>> GetByName(string name, CancellationToken cancellationToken = default) => throw new NotImplementedException();

	public Task<TGroup?> GetWithChildrenById(Guid id, CancellationToken cancellationToken = default) =>
		Entities.AsNoTracking().Include(entity => entity.Children)
			.SingleOrDefaultAsync(entity => entity.Id == id, cancellationToken);

	public Task<int> GetMaxOrderInParent(Guid? parentId, CancellationToken cancellationToken = default) => throw new NotImplementedException();

	public Task<TGroup?> GetWithContentsById(Guid id, CancellationToken cancellationToken = default) =>
		Entities.AsNoTracking().Include(entity => entity.Children).Include(entity => entity.Elements)
			.SingleOrDefaultAsync(entity => entity.Id == id, cancellationToken);

	public Task<int> GetCountInParent(Guid? parentId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
}
