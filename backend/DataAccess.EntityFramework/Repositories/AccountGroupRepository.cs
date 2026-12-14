using Business.Models.Entities;
using DataAccess.Contracts.Repositories;
using DataAccess.EntityFramework.Repositories.Base;

namespace DataAccess.EntityFramework.Repositories;

internal sealed class AccountGroupRepository : GroupRepository<AccountGroup, Account>, IAccountGroupRepository
{
	public AccountGroupRepository(AppDbContext context) : base(context)
	{
	}
}
