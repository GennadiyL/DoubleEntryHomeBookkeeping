using System.Globalization;
using Master.Contracts.Services;
using Master.Contracts.Services.Synchronizations;

namespace Dehb.WebApi.Endpoints;

/// <summary>
/// Master operations for the local Postman host.
/// </summary>
internal static class MasterEndpoint
{
	public static async Task<IResult> SynchronizeHandler(
		SynchronizeRequest request,
		IMasterService service,
		CancellationToken cancellationToken = default) =>
		Results.Ok(await service.Synchronize(request, cancellationToken));

	public static async Task<IResult> DownloadHandler(
		[AsParameters] DownloadRequest request,
		HttpResponse response,
		IMasterService service,
		CancellationToken cancellationToken = default)
	{
		DownloadResponse result = await service.Download(request, cancellationToken);
		response.Headers["X-Revision"] = result.Revision.ToString(CultureInfo.InvariantCulture);
		return Results.Stream(
			result.Content,
			"application/octet-stream",
			"snapshot.db");
	}

	public static async Task<IResult> AcknowledgeHandler(
		AcknowledgeRequest request,
		IMasterService service,
		CancellationToken cancellationToken = default) =>
		Results.Ok(await service.Acknowledge(request, cancellationToken));
}
