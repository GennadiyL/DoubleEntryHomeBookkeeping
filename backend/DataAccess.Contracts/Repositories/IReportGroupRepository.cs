using Business.Models.Entities.Reporting;
using DataAccess.Contracts.Repositories.Base;

namespace DataAccess.Contracts.Repositories;

/// <summary>
/// Persists report groups through the shared group repository contract.
/// Supports full group reads and explicitly requested hierarchy contents.
/// The protected root belongs to the same persistent group family.
/// Loaded contents may include complete report instructions.
/// Lightweight report tree reads use the separate report repository projection.
/// Business services own root protection, movement and merging rules.
/// Repository writes participate in the calling unit of work.
/// No report calculation or definition conversion belongs to this contract.
/// </summary>
public interface IReportGroupRepository : IGroupRepository<ReportGroup, Report>
{
}
