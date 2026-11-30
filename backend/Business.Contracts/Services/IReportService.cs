using Business.Contracts.Base.Services;
using Business.Contracts.Services.Reports;
using Business.Models.Entities.Reporting;

namespace Business.Contracts.Services;

/// <summary>
/// Provides report catalog editing, movement and full editor reads.
/// Add and Update accept the complete catalog values and Json instructions.
/// GetById returns the saved Json without interpreting or cleaning selections.
/// Reporting handles definition conversion and calculation separately.
/// Group movement changes catalog membership without rewriting Json.
/// CombineElements is unsupported and throws NotSupportedException.
/// Deletion follows the shared catalog soft-delete and ordering rules.
/// Each mutation commits its changes and tracking atomically.
/// </summary>
public interface IReportService :
	IElementService<ReportGroup, Report>,
	IUpdateEntityService<ReportParam>,
	IReadEntityService<ReportInfo>
{
}
