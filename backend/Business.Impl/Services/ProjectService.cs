using Business.Contracts.Services;
using Business.Impl.Services.Base;
using Business.Models.Entities;
using DataAccess.Contracts;
using DataAccess.Contracts.Repositories;
using Shared.Contracts;

namespace Business.Impl.Services;

internal sealed class ProjectService : ElementService<ProjectGroup, Project>, IProjectService
{
	protected override IProjectRepository Repository => UnitOfWorkFactory.CreateLocal().ProjectRepo;
	protected override IProjectGroupRepository GroupRepository => UnitOfWorkFactory.CreateLocal().ProjectGroupRepo;

	public ProjectService(ISharedContext sharedContext, IUnitOfWorkFactory unitOfWorkFactory)
		: base(sharedContext, unitOfWorkFactory)
	{
	}

	protected override Task<ICollection<Account>> GetReferencingAccounts(Guid elementId, CancellationToken cancellationToken = default) =>
		UnitOfWorkFactory.CreateLocal().AccountRepo.GetByProjectId(elementId, cancellationToken);

	protected override void ReplaceAccountReference(Account account, Project destination)
	{
		account.ProjectId = destination.Id;
		account.Project = destination;
	}
}
