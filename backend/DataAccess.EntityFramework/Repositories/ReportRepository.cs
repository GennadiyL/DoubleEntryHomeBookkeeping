using Business.Models.Entities.Reporting;
using Microsoft.EntityFrameworkCore;
using DataAccess.Contracts.Repositories;
using DataAccess.EntityFramework.Repositories.Base;

namespace DataAccess.EntityFramework.Repositories;

/// <summary>
/// Persists the report catalog through the shared EF repository behavior.
/// Writes capture scalar values and foreign keys only.
/// GetLiveWithoutJson returns detached Report entities with Json empty and omits the column.
/// Full reads retain Json and include requested relationships without extra queries.
/// Participates in the caller's scoped unit of work and transaction.
/// Business services own validation, ordering decisions and deletion policy.
/// Saved instructions are stored without interpretation or report calculation.
/// </summary>
internal sealed class ReportRepository : ElementRepository<ReportGroup, Report>, IReportRepository
{
	private readonly AppDbContext _context;

	public ReportRepository(AppDbContext context) : base(context)
	{
		_context = context;
	}

	public Task<List<Report>> GetLiveWithoutJson(CancellationToken cancellationToken = default) =>
		_context.Set<Report>().AsNoTracking().Where(report => report.DeleteRevision == null)
			.Select(report => new Report
			{
				Id = report.Id, GroupId = report.GroupId, Name = report.Name,
				Description = report.Description, Order = report.Order, IsFavorite = report.IsFavorite,
				EditRevision = report.EditRevision, DeleteRevision = report.DeleteRevision,
				ModificationType = report.ModificationType, Json = string.Empty
			}).ToListAsync(cancellationToken);
}
