using Microsoft.EntityFrameworkCore;
using Business.Models.Entities.Interfaces;
using DataAccess.Contracts.Repositories.Base;

namespace DataAccess.EntityFramework.Repositories.Base;

internal abstract class ElementRepository<TGroup, TElement> : TrackedRepository<TElement>, IElementRepository<TGroup, TElement>
	where TGroup : class, IGroupEntity<TGroup, TElement>
	where TElement : class, IElementEntity<TGroup, TElement>, ITrackedEntity
{
	public ElementRepository(AppDbContext context) : base(context)
	{
	}

	public async Task<List<(Guid Id, Guid GroupId)>> GetGroupAssignments(CancellationToken cancellationToken = default)
	{
		var elements = await Entities.AsNoTracking()
			.Where(entity => entity.DeleteRevision == null)
			.Select(entity => new { entity.Id, entity.GroupId })
			.ToListAsync(cancellationToken);
		return elements.Select(element => (element.Id, element.GroupId)).ToList();
	}

	public Task<ICollection<TElement>> GetByName(string name, CancellationToken cancellationToken = default) => throw new NotImplementedException();

	public Task<TGroup> GetGroupWithElementsByGroupId(Guid groupId, CancellationToken cancellationToken = default) => throw new NotImplementedException();

	public Task<int> GetMaxOrderInGroup(Guid groupId, CancellationToken cancellationToken = default) => throw new NotImplementedException();

	public Task<int> GetCountInGroup(Guid groupId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
}
