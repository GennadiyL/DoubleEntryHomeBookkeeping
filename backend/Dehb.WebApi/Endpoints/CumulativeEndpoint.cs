using Business.Contracts.Services;

namespace Dehb.WebApi.Endpoints;

/// <summary>
/// Cumulative operations for the local Postman host.
/// </summary>
internal static class CumulativeEndpoint
{
	public static async Task<IResult> RebuildHandler(ICumulativeService service, CancellationToken cancellationToken = default)
	{
		await service.Rebuild(cancellationToken);
		return Results.Ok();
	}
}
