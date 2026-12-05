using Business.Models.Entities.Interfaces;

namespace DataAccess.Contracts.Repositories.Base;

/// <summary>
/// Defines shared persistence operations for grouped catalog elements.
/// Full reads expose persistent business entities.
/// GetGroupAssignments returns live element identities and their group identities.
/// Assignment projection reads only Id and GroupId columns.
/// Deleted elements are excluded without loading their content.
/// Business services interpret classification membership and report selection.
/// The repository does not normalize selection overrides.
/// Writes participate in the calling unit of work.
/// </summary>
public interface IElementRepository<TGroup, TElement> : ITrackedRepository<TElement>
	where TGroup : class, IGroupEntity<TGroup, TElement>
	where TElement : class, IElementEntity<TGroup, TElement>, ITrackedEntity
{
	public Task<List<(Guid Id, Guid GroupId)>> GetGroupAssignments(CancellationToken cancellationToken = default);

	public Task<ICollection<TElement>> GetByName(string name, CancellationToken cancellationToken = default);
	public Task<TGroup> GetGroupWithElementsByGroupId(Guid groupId, CancellationToken cancellationToken = default);
	public Task<int> GetMaxOrderInGroup(Guid groupId, CancellationToken cancellationToken = default);
	public Task<int> GetCountInGroup(Guid groupId, CancellationToken cancellationToken = default);
}
