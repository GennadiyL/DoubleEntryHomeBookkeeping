using Business.Models.Entities;
using DataAccess.Contracts.Repositories;
using DataAccess.EntityFramework.Repositories.Base;

namespace DataAccess.EntityFramework.Repositories;

internal sealed class CorrespondentGroupRepository : GroupRepository<CorrespondentGroup, Correspondent>, ICorrespondentGroupRepository
{
	public CorrespondentGroupRepository(AppDbContext context) : base(context)
	{
	}
}
