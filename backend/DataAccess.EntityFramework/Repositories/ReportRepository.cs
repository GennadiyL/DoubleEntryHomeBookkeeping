using Microsoft.EntityFrameworkCore;
using DataAccess.Contracts.Repositories;
using DataAccess.Core.Behaviors;
using DataAccess.EntityFramework.Models;
using DataAccess.EntityFramework.Repositories.Base;
using ReportEntity = Business.Models.Entities.Reporting.Report;
using ReportGroupEntity = Business.Models.Entities.Reporting.ReportGroup;

namespace DataAccess.EntityFramework.Repositories;

/// <summary>
/// Persists the report catalog through the shared EF repository behavior.
/// Exposes business entities while keeping DAL models internal.
/// Maps write inputs to scalar values and foreign keys only.
/// GetLiveWithoutJson returns detached Report entities with Json empty and omits the column.
/// Full reads retain Json and map explicitly loaded relationships without extra queries.
/// Participates in the caller's scoped unit of work and transaction.
/// Business services own validation, ordering decisions and deletion policy.
/// Saved instructions are stored without interpretation or report calculation.
/// </summary>
internal sealed class ReportRepository : ElementRepository<ReportGroupEntity, ReportEntity, Report>, IReportRepository
{
	private readonly AppDbContext _context;

	public ReportRepository(AppDbContext context, IMapper mapper) : base(context, mapper)
	{
		_context = context;
	}

	public Task<List<ReportEntity>> GetLiveWithoutJson(CancellationToken cancellationToken = default) =>
		_context.Set<Report>().AsNoTracking().Where(report => report.DeleteRevision == null)
			.Select(report => new ReportEntity
			{
				Id = report.Id, GroupId = report.GroupId, Name = report.Name,
				Description = report.Description, Order = report.Order, IsFavorite = report.IsFavorite,
				EditRevision = report.EditRevision, DeleteRevision = report.DeleteRevision,
				ModificationType = report.ModificationType, Json = string.Empty
			}).ToListAsync(cancellationToken);
}
