using Business.Models.Entities.Reporting;
using DataAccess.Contracts.Repositories;
using DataAccess.EntityFramework.Repositories.Base;

namespace DataAccess.EntityFramework.Repositories;

/// <summary>
/// Persists report groups through the shared EF group repository behavior.
/// Writes capture scalar values and foreign keys only.
/// Reads return detached groups and explicitly requested hierarchy contents.
/// Loaded report contents retain their Json instructions.
/// Lightweight report tree reads use the report repository instead.
/// Business services own root protection, ordering, movement and merging.
/// Writes participate in the calling scoped unit of work and its save boundary.
/// </summary>
internal sealed class ReportGroupRepository : GroupRepository<ReportGroup, Report>, IReportGroupRepository
{
	public ReportGroupRepository(AppDbContext context) : base(context)
	{
	}
}
