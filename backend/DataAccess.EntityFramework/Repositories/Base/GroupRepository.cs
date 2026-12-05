using Business.Models.Entities.Interfaces;
using DataAccess.Contracts.Repositories.Base;
using DataAccess.Core.Behaviors;
using DataAccess.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace DataAccess.EntityFramework.Repositories.Base;

internal abstract class GroupRepository<TGroup, TElement, TD> : TrackedRepository<TGroup, TD>, IGroupRepository<TGroup, TElement>
	where TGroup : class, IGroupEntity<TGroup, TElement>, ITrackedEntity, new()
	where TElement : class, IElementEntity<TGroup, TElement>, new()
	where TD : class, IDalEntity, new()
{
	public GroupRepository(AppDbContext context, IMapper mapper) : base(context, mapper)
	{
	}

	public async Task<List<(Guid Id, Guid ParentId)>> GetHierarchy(CancellationToken cancellationToken = default)
	{
		var groups = await Entities.AsNoTracking()
			.Where(entity => EF.Property<long?>(entity, "DeleteRevision") == null)
			.Select(entity => new { entity.Id, ParentId = EF.Property<Guid>(entity, "ParentId") })
			.ToListAsync(cancellationToken);
		return groups.Select(group => (group.Id, group.ParentId)).ToList();
	}

	public Task<ICollection<TGroup>> GetByName(string name, CancellationToken cancellationToken = default) => throw new NotImplementedException();

	public async Task<TGroup?> GetWithChildrenById(Guid id, CancellationToken cancellationToken = default)
	{
		TD? group = await Entities.AsNoTracking().Include("Children")
			.SingleOrDefaultAsync(entity => entity.Id == id, cancellationToken);
		return group is null ? null : Mapper.Map<TD, TGroup>(group);
	}

	public Task<int> GetMaxOrderInParent(Guid? parentId, CancellationToken cancellationToken = default) => throw new NotImplementedException();

	public async Task<TGroup?> GetWithContentsById(Guid id, CancellationToken cancellationToken = default)
	{
		TD? group = await Entities.AsNoTracking().Include("Children").Include("Elements")
			.SingleOrDefaultAsync(entity => entity.Id == id, cancellationToken);
		return group is null ? null : Mapper.Map<TD, TGroup>(group);
	}

	public Task<int> GetCountInParent(Guid? parentId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
}
