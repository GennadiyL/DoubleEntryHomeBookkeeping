using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Shared.Contracts;
using Shared.NLog.Logging;

namespace Shared.NLog;

/// <summary>
/// Selects local file logging for a host that has registered the Shared module.
/// The host calls CleanUp on its singleton logger at startup.
/// All scopes share the same logger through ISharedContext.
/// The host supplies IConfiguration and the Shared module provides IDateTimeService.
/// The registration leaves framework logging providers unchanged.
/// No file is opened until the first enabled event.
/// </summary>
public static class NLogDiConfiguration
{
	public static void AddNLogModule(this IServiceCollection services)
	{
		services.TryAddSingleton<LogFiles>();
		services.Replace(ServiceDescriptor.Singleton<ILogService, NLogService>());
	}
}
