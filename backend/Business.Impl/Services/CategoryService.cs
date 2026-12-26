using Business.Contracts.Services;
using Business.Impl.Services.Base;
using Business.Models.Entities;
using DataAccess.Contracts;
using DataAccess.Contracts.Repositories;
using Shared.Contracts;

namespace Business.Impl.Services;

internal sealed class CategoryService : ElementService<CategoryGroup, Category>, ICategoryService
{
	protected override ICategoryRepository Repository => UnitOfWorkFactory.CreateLocal().CategoryRepo;
	protected override ICategoryGroupRepository GroupRepository => UnitOfWorkFactory.CreateLocal().CategoryGroupRepo;

	public CategoryService(ISharedContext sharedContext, IUnitOfWorkFactory unitOfWorkFactory)
		: base(sharedContext, unitOfWorkFactory)
	{
	}

	protected override Task<ICollection<Account>> GetReferencingAccounts(Guid elementId, CancellationToken cancellationToken = default) =>
		UnitOfWorkFactory.CreateLocal().AccountRepo.GetByCategoryId(elementId, cancellationToken);

	protected override void ReplaceAccountReference(Account account, Category destination)
	{
		account.CategoryId = destination.Id;
		account.Category = destination;
	}
}
