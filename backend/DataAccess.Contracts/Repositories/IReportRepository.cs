using Business.Models.Entities.Reporting;
using DataAccess.Contracts.Repositories.Base;

namespace DataAccess.Contracts.Repositories;

/// <summary>
/// Persists report entities within the report catalog.
/// Inherited full reads include saved Json instructions.
/// GetLiveWithoutJson returns only live reports with Json set to an empty string.
/// Its database projection omits Json rather than loading and clearing it.
/// The lightweight read retains scalar catalog and tracking values.
/// Navigation properties are not loaded by the lightweight read.
/// Business services own validation, ordering and deletion decisions.
/// Writes participate in the calling unit of work and preserve supplied Json.
/// </summary>
public interface IReportRepository : IElementRepository<ReportGroup, Report>
{
	public Task<List<Report>> GetLiveWithoutJson(CancellationToken cancellationToken = default);
}
