using Dehb.WebApi.Params;
using Exchange.Models.Databases;
using Master.Contracts.Services;

namespace Dehb.WebApi.Endpoints;

/// <summary>
/// Master Administration operations for the local Postman host.
/// </summary>
internal static class MasterAdministrationEndpoint
{
	public static async Task<IResult> ListMastersHandler(IMasterAdministrationService service, CancellationToken cancellationToken = default) =>
		Results.Ok(await service.ListMasters(cancellationToken));

	public static async Task<IResult> CreateMasterHandler(
		string localDatasetKey,
		HttpRequest request,
		IMasterAdministrationService service,
		CancellationToken cancellationToken = default) =>
		Results.Ok(await service.CreateMaster(new CreateMasterParam
		{
			LocalDatasetKey = localDatasetKey,
			Snapshot = request.Body
		}, cancellationToken));

	public static async Task<IResult> RegisterLocalHandler(
		RegistrationParam param,
		IMasterAdministrationService service,
		CancellationToken cancellationToken = default) =>
		Results.Ok(await service.RegisterLocal(
			param.MasterDatasetKey,
			param.LocalDatasetKey,
			cancellationToken));

	public static async Task<IResult> UnregisterLocalHandler(
		RegistrationParam param,
		IMasterAdministrationService service,
		CancellationToken cancellationToken = default)
	{
		await service.UnregisterLocal(
			param.MasterDatasetKey,
			param.LocalDatasetKey,
			cancellationToken);
		return Results.Ok();
	}

	public static async Task<IResult> DeleteMasterHandler(
		MasterKeyParam param,
		IMasterAdministrationService service,
		CancellationToken cancellationToken = default)
	{
		await service.DeleteMaster(param.MasterDatasetKey, cancellationToken);
		return Results.Ok();
	}
}
