using DataAccess.Contracts;
using DataAccess.Contracts.Commands;
using DataAccess.Core.EntityFramework.Contracts;
using DataAccess.EntityFramework.Utils;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace DataAccess.EntityFramework.SqLite.Commands;

/// <summary>Accepts a standalone baseline and removes Local-only configuration when publishing a Master.</summary>
internal sealed class ResetSynchronizationCommand : IResetSynchronizationCommand
{
	public async Task Reset(IAppUnitOfWork unit, CancellationToken cancellationToken = default)
	{
		DatabaseFacade database = ((IEntityFrameworkUnitOfWork)unit).Database;
		await database.ExecuteSqlRawAsync("DELETE FROM LocalJson; DELETE FROM LocalRegistration;", cancellationToken);
		if (unit is IMasterUnitOfWork)
		{
			await database.ExecuteSqlRawAsync("DELETE FROM LocalConfig;", cancellationToken);
		}
		await TrackingSql.Accept(database, cancellationToken);
	}
}
