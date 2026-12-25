using Business.Models.Entities.Synchronizations;
using Microsoft.EntityFrameworkCore;
using DataAccess.Contracts.Repositories;
using DataAccess.Core.EntityFramework.Behaviors;

namespace DataAccess.EntityFramework.Repositories;

/// <summary>
/// Records one Local copy registered with this Master dataset.
/// LocalDatasetKey is stable and unique within the dataset.
/// SyncDateTime is the Master UTC timestamp of the last successful acknowledgement.
/// It remains null until the initial installation has been acknowledged.
/// SyncRevision is the latest installed revision confirmed to Master.
/// It can lag behind the actual Local revision while acknowledgement is pending.
/// Master uses these values for synchronization history and deletion-marker retention.
/// This metadata is not captured or merged as a Local business change.
/// </summary>
internal sealed class LocalRegistrationRepository : Repository<AppDbContext, LocalRegistration>, ILocalRegistrationRepository
{
	public LocalRegistrationRepository(AppDbContext context) : base(context)
	{
	}

	public Task<LocalRegistration?> GetByLocalDatasetKey(string localDatasetKey, CancellationToken cancellationToken = default) =>
		Entities.AsNoTracking()
			.SingleOrDefaultAsync(item => item.LocalDatasetKey == localDatasetKey, cancellationToken);

	public void Remove(LocalRegistration registration) => Entities.Remove(registration);
}
