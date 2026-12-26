using Microsoft.EntityFrameworkCore.Infrastructure;

namespace DataAccess.Core.EntityFramework.Contracts;

public interface IEntityFrameworkUnitOfWork
{
	public DatabaseFacade Database { get; }
}
