using Business.Models.Entities.Interfaces;

namespace DataAccess.Contracts.Repositories.Base;

/// <summary>
/// Defines shared persistence operations for catalog groups.
/// Full reads may include explicitly requested children and elements.
/// GetHierarchy returns only live group identities and their parent identities.
/// The root is included with its self-parent relationship.
/// Hierarchy projection reads only Id and ParentId columns.
/// Business services interpret selection inheritance and enforce hierarchy rules.
/// The repository does not normalize report selections.
/// Writes participate in the calling unit of work.
/// </summary>
public interface IGroupRepository<TGroup, TElement> : ITrackedRepository<TGroup>
	where TGroup : class, IGroupEntity<TGroup, TElement>, ITrackedEntity
	where TElement : class, IElementEntity<TGroup, TElement>
{
	public Task<List<(Guid Id, Guid ParentId)>> GetHierarchy(CancellationToken cancellationToken = default);

	public Task<ICollection<TGroup>> GetByName(string name, CancellationToken cancellationToken = default);
	public Task<TGroup?> GetWithChildrenById(Guid id, CancellationToken cancellationToken = default);
	public Task<TGroup?> GetWithContentsById(Guid id, CancellationToken cancellationToken = default);
	public Task<int> GetMaxOrderInParent(Guid? parentId, CancellationToken cancellationToken = default);
	public Task<int> GetCountInParent(Guid? parentId, CancellationToken cancellationToken = default);
}
