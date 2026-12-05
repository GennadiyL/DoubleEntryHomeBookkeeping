using Microsoft.Extensions.DependencyInjection;
using Reporting.Contracts.Services;
using Reporting.Impl.Operations.ReportCleanup;
using Reporting.Impl.Operations.ReportCsv;
using Reporting.Impl.Services;

namespace Reporting.Impl;

/// <summary>
/// Registers report handling and its internal cleanup and CSV operations.
/// Hosts opt into the module through the service collection.
/// All implementations share the caller's dependency injection scope.
/// The shared context and unit of work are supplied by host composition.
/// Catalog persistence remains registered by the Business module.
/// Definition conversion and CSV export are implemented without persistence.
/// Remaining handling methods are implemented in separate steps.
/// Registration performs no database reads or writes.
/// </summary>
public static class ReportingDiConfiguration
{
	public static void AddReportingModule(this IServiceCollection services)
	{
		services.AddScoped<IReportHandlingService, ReportHandlingService>();
		services.AddScoped<IReportCleanupOperation, ReportCleanupOperation>();
		services.AddScoped<IReportCsvOperation, ReportCsvOperation>();
	}
}
