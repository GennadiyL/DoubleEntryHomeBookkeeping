using DataAccess.Contracts.Repositories;
using DataAccess.Contracts.Repositories.Base;
using DataAccess.Core.Behaviors;
using DataAccess.EntityFramework.Models;
using DataAccess.EntityFramework.Repositories.Base;
using ReportGroupEntity = Business.Models.Entities.Reporting.ReportGroup;
using ReportEntity = Business.Models.Entities.Reporting.Report;

namespace DataAccess.EntityFramework.Repositories;

/// <summary>
/// Persists report groups through the shared EF group repository behavior.
/// Exposes business entities while keeping DAL models internal.
/// Maps write inputs to scalar values and foreign keys only.
/// Reads return detached groups and explicitly requested hierarchy contents.
/// Loaded report contents retain their Json instructions.
/// Lightweight report tree reads use the report repository instead.
/// Business services own root protection, ordering, movement and merging.
/// Writes participate in the calling scoped unit of work and its save boundary.
/// </summary>
internal sealed class ReportGroupRepository : GroupRepository<ReportGroupEntity, ReportEntity, ReportGroup>, IReportGroupRepository
{
	public ReportGroupRepository(AppDbContext context, IMapper mapper) : base(context, mapper)
	{
	}
}
