using Synchronization.Contracts.Services;

namespace Dehb.WebApi.Endpoints;

/// <summary>
/// Synchronization operations for the local Postman host.
/// </summary>
internal static class SynchronizationEndpoint
{
	public static async Task<IResult> SynchronizeHandler(ISynchronizationService service, CancellationToken cancellationToken = default) =>
		Results.Ok(await service.Synchronize(cancellationToken));
}
