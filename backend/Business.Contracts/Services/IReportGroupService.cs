using Business.Contracts.Base.Services;
using Business.Contracts.Services.Reports;
using Business.Contracts.Services.Trees;
using Business.Models.Entities.Reporting;

namespace Business.Contracts.Services;

/// <summary>
/// Provides report group reads and maintenance for the catalog hierarchy.
/// Uses shared group editor, ordering and favorite operations.
/// The fixed root is included in reads and protected from mutation.
/// GetReportsTree supplies lightweight report records without Json.
/// Full report instructions belong to the separate report editor read.
/// Group movement and merging preserve the contained report instructions.
/// Report group merging remains supported when element merging is not.
/// State-changing actions commit affected catalog rows and tracking atomically.
/// </summary>
public interface IReportGroupService :
	IGroupService<ReportGroup, Report>,
	IUpdateEntityService<GroupParam>,
	IReadEntityService<GroupInfo>
{
	/// <summary>
	/// Returns live report groups and lightweight report elements for catalog browsing.
	/// Includes the root once and reports assigned directly to it.
	/// The underlying database query excludes Json; opening an editor uses GetById.
	/// This detached read does not change definitions or synchronization metadata.
	/// </summary>
	public Task<ReportTreeInfo> GetReportsTree(CancellationToken cancellationToken = default);
}
