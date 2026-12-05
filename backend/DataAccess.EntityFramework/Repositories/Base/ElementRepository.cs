using Microsoft.EntityFrameworkCore;
using Business.Models.Entities.Interfaces;
using DataAccess.Contracts.Repositories.Base;
using DataAccess.Core.Behaviors;
using DataAccess.Core.Entities;

namespace DataAccess.EntityFramework.Repositories.Base;

internal abstract class ElementRepository<TGroup, TElement, TD> : TrackedRepository<TElement, TD>, IElementRepository<TGroup, TElement>
	where TGroup : class, IGroupEntity<TGroup, TElement>, new()
	where TElement : class, IElementEntity<TGroup, TElement>, ITrackedEntity, new()
	where TD : class, IDalEntity, new()
{
	public ElementRepository(AppDbContext context, IMapper mapper) : base(context, mapper)
	{
	}

	public async Task<List<(Guid Id, Guid GroupId)>> GetGroupAssignments(CancellationToken cancellationToken = default)
	{
		var elements = await Entities.AsNoTracking()
			.Where(entity => EF.Property<long?>(entity, "DeleteRevision") == null)
			.Select(entity => new { entity.Id, GroupId = EF.Property<Guid>(entity, "GroupId") })
			.ToListAsync(cancellationToken);
		return elements.Select(element => (element.Id, element.GroupId)).ToList();
	}

	public Task<ICollection<TElement>> GetByName(string name, CancellationToken cancellationToken = default) => throw new NotImplementedException();

	public Task<TGroup> GetGroupWithElementsByGroupId(Guid groupId, CancellationToken cancellationToken = default) => throw new NotImplementedException();

	public Task<int> GetMaxOrderInGroup(Guid groupId, CancellationToken cancellationToken = default) => throw new NotImplementedException();

	public Task<int> GetCountInGroup(Guid groupId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
}
