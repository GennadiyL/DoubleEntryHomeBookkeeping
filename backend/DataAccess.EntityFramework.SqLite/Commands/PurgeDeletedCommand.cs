using DataAccess.Contracts;
using DataAccess.Contracts.Commands;
using DataAccess.Core.EntityFramework.Contracts;
using DataAccess.EntityFramework.Utils;

namespace DataAccess.EntityFramework.SqLite.Commands;

/// <summary>Deletes acknowledged tombstones from the Master in dependency order.</summary>
internal sealed class PurgeDeletedCommand : IPurgeDeletedCommand
{
	public Task<int> Purge(
		IMasterUnitOfWork unit,
		long revision,
		CancellationToken cancellationToken = default) =>
		TrackingSql.Purge(
			((IEntityFrameworkUnitOfWork)unit).Database,
			revision,
			cancellationToken);
}
