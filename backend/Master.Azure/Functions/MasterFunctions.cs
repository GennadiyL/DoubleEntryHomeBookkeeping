using System.Globalization;
using Exchange.Models.Databases;
using Master.Contracts.Services;
using Master.Contracts.Services.Synchronizations;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Shared.Contracts;

namespace Master.Azure.Functions;

/// <summary>
/// Exposes the Master administration and synchronization contracts over HTTP.
/// All triggers use the worker's shared bearer authentication middleware.
/// The authorized invocation scope supplies the Owner to the Master services.
/// Administration accepts the originating SQLite backup as a binary request body.
/// Synchronization exchanges the ordered batch document as JSON.
/// Download returns the snapshot stream together with its revision header.
/// Registration, publication and acknowledgement stay in the business services.
/// </summary>
public sealed partial class MasterFunctions
{
	private readonly IMasterAdministrationService _administration;
	private readonly IMasterService _master;
	private readonly ISharedContext _sharedContext;

	public MasterFunctions(
		IMasterAdministrationService administration,
		IMasterService master,
		ISharedContext sharedContext)
	{
		_administration = administration;
		_master = master;
		_sharedContext = sharedContext;
	}

	[Function(nameof(ListMasters))]
	public Task<IActionResult> ListMasters(
		[HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "master-administration/list-masters")] HttpRequest request,
		CancellationToken cancellationToken) => Execute(
			request,
			async token => new JsonResult(await _administration.ListMasters(token)),
			cancellationToken);

	[Function(nameof(CreateMaster))]
	public Task<IActionResult> CreateMaster(
		[HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "master-administration/create-master")] HttpRequest request,
		CancellationToken cancellationToken) => Execute(
			request,
			async token =>
			{
				if (request.ContentLength == 0)
				{
					throw new BadHttpRequestException("Missing snapshot.");
				}
				CreateMasterParam input = new()
				{
					LocalDatasetKey = QueryKey(request, "localDatasetKey"),
					Snapshot = request.Body
				};
				return new JsonResult(await _administration.CreateMaster(input, token));
			},
			cancellationToken);

	[Function(nameof(RegisterLocal))]
	public Task<IActionResult> RegisterLocal(
		[HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "master-administration/register-local")] HttpRequest request,
		CancellationToken cancellationToken) => Execute(
			request,
			async token =>
			{
				RegistrationParam input = await ReadBody<RegistrationParam>(request, token);
				long revision = await _administration.RegisterLocal(
					input.MasterDatasetKey,
					input.LocalDatasetKey,
					token);
				return new JsonResult(revision);
			},
			cancellationToken);

	[Function(nameof(UnregisterLocal))]
	public Task<IActionResult> UnregisterLocal(
		[HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "master-administration/unregister-local")] HttpRequest request,
		CancellationToken cancellationToken) => Execute(
			request,
			async token =>
			{
				RegistrationParam input = await ReadBody<RegistrationParam>(request, token);
				await _administration.UnregisterLocal(
					input.MasterDatasetKey,
					input.LocalDatasetKey,
					token);
				return new OkResult();
			},
			cancellationToken);

	[Function(nameof(DeleteMaster))]
	public Task<IActionResult> DeleteMaster(
		[HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "master-administration/delete-master")] HttpRequest request,
		CancellationToken cancellationToken) => Execute(
			request,
			async token =>
			{
				MasterKeyParam input = await ReadBody<MasterKeyParam>(request, token);
				await _administration.DeleteMaster(input.MasterDatasetKey, token);
				return new OkResult();
			},
			cancellationToken);

	[Function(nameof(Synchronize))]
	public Task<IActionResult> Synchronize(
		[HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "master/synchronize")] HttpRequest request,
		CancellationToken cancellationToken) => Execute(
			request,
			async token =>
			{
				SynchronizeRequest input = await ReadBody<SynchronizeRequest>(request, token);
				return new JsonResult(await _master.Synchronize(input, token));
			},
			cancellationToken);

	[Function(nameof(Download))]
	public Task<IActionResult> Download(
		[HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "master/download")] HttpRequest request,
		CancellationToken cancellationToken) => Execute(
			request,
			async token =>
			{
				DownloadRequest input = new()
				{
					MasterDatasetKey = QueryKey(request, "masterDatasetKey"),
					LocalDatasetKey = QueryKey(request, "localDatasetKey"),
					MinimumRevision = MinimumRevision(request)
				};
				DownloadResponse result = await _master.Download(input, token);
				request.HttpContext.Response.Headers["X-Revision"] = result.Revision.ToString(CultureInfo.InvariantCulture);
				return new FileStreamResult(result.Content, "application/octet-stream") { FileDownloadName = "snapshot.db" };
			},
			cancellationToken);

	[Function(nameof(Acknowledge))]
	public Task<IActionResult> Acknowledge(
		[HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "master/acknowledge")] HttpRequest request,
		CancellationToken cancellationToken) => Execute(
			request,
			async token =>
			{
				AcknowledgeRequest input = await ReadBody<AcknowledgeRequest>(request, token);
				return new JsonResult(await _master.Acknowledge(input, token));
			},
			cancellationToken);
}
