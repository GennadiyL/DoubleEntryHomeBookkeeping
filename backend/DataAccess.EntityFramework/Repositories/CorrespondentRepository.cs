using Business.Models.Entities;
using DataAccess.Contracts.Repositories;
using DataAccess.EntityFramework.Repositories.Base;

namespace DataAccess.EntityFramework.Repositories;

internal sealed class CorrespondentRepository : ElementRepository<CorrespondentGroup, Correspondent>, ICorrespondentRepository
{
	public CorrespondentRepository(AppDbContext context) : base(context)
	{
	}
}
