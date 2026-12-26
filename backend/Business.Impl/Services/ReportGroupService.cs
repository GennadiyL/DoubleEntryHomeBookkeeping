using Business.Contracts.Base.Services;
using Business.Contracts.Services;
using Business.Contracts.Services.Reports;
using Business.Contracts.Services.Trees;
using Business.Impl.Services.Base;
using Business.Models.Entities.Reporting;
using Business.Models.Exceptions;
using DataAccess.Contracts;
using DataAccess.Contracts.Repositories;
using Shared.Contracts;

namespace Business.Impl.Services;

/// <summary>
/// Implements report group maintenance through shared catalog behavior.
/// Retains root protection, movement, merging and atomic tracking.
/// Report tree reads use a repository projection without Json.
/// Full instructions belong to the report editor service.
/// Groups and reports are separate flat collections.
/// The service supplies labels and deterministic catalog ordering.
/// Both tree contracts use lightweight reads.
/// Group changes preserve saved report instructions.
/// </summary>
internal sealed class ReportGroupService : GroupService<ReportGroup, Report>, IReportGroupService
{
	protected override IReportGroupRepository Repository => UnitOfWorkFactory.CreateLocal().ReportGroupRepo;
	protected override IReportRepository ElementRepository => UnitOfWorkFactory.CreateLocal().ReportRepo;

	public ReportGroupService(ISharedContext sharedContext, IUnitOfWorkFactory unitOfWorkFactory)
		: base(sharedContext, unitOfWorkFactory)
	{
	}

	public async Task<ReportTreeInfo> GetReportsTree(CancellationToken cancellationToken = default)
	{
		ReportTreeInfo result = new();
		result.Groups.AddRange(await GetAllGroups(cancellationToken));
		Dictionary<Guid, GroupInfo> groups = result.Groups.ToDictionary(group => group.Id);
		List<Report> reports = await UnitOfWorkFactory.CreateLocal().ReportRepo.GetLiveWithoutJson(cancellationToken);
		foreach (Report report in reports.OrderBy(item => item.Order)
			.ThenBy(item => item.Id.ToString("D"), StringComparer.Ordinal))
		{
			if (!groups.TryGetValue(report.GroupId, out GroupInfo? group))
			{
				throw new GroupNotFoundException("The report group does not exist or is deleted.");
			}
			result.Elements.Add(new ReportElementInfo
			{
				Id = report.Id, GroupId = report.GroupId, GroupName = group.Name,
				Name = report.Name, Description = report.Description, Order = report.Order,
				IsFavorite = report.IsFavorite
			});
		}
		return result;
	}

	async Task<TreeInfo> IGroupService<ReportGroup, Report>.GetTree(CancellationToken cancellationToken)
	{
		ReportTreeInfo reports = await GetReportsTree(cancellationToken);
		TreeInfo result = new();
		result.Groups.AddRange(reports.Groups);
		result.Elements.AddRange(reports.Elements);
		return result;
	}
}
