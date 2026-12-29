using Business.Contracts.Services.Reports;

namespace Dehb.WebApi.Params;

public record UpdateReportParam : ReportParam
{
	public Guid EntityId { get; set; }
}
