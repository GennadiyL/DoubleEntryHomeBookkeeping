using Dehb.WebApi.Params;
using Master.Contracts.Services.Security;
using Synchronization.Contracts.Services;
using Synchronization.Contracts.Services.LocalSetups;

namespace Dehb.WebApi.Endpoints;

/// <summary>
/// Local Setup operations for the local Postman host.
/// </summary>
internal static class LocalSetupEndpoint
{
	public static async Task<IResult> GetCurrentLocalHandler(ILocalSetupService service, CancellationToken cancellationToken = default) =>
		Results.Ok(await service.GetCurrentLocal(cancellationToken));

	public static async Task<IResult> GetLocalsHandler(ILocalSetupService service, CancellationToken cancellationToken = default) =>
		Results.Ok(await service.GetLocals(cancellationToken));

	public static async Task<IResult> OpenLocalHandler(
		LocalKeyParam param,
		ILocalSetupService service,
		CancellationToken cancellationToken = default)
	{
		await service.OpenLocal(param.LocalDatasetKey, cancellationToken);
		return Results.Ok();
	}

	public static async Task<IResult> CreateLocalHandler(
		CreateLocalParam param,
		ILocalSetupService service,
		CancellationToken cancellationToken = default) =>
		Results.Ok(await service.CreateLocal(param, cancellationToken));

	public static async Task<IResult> GetMastersHandler(
		IMasterOwnerContext owner,
		ILocalSetupService service,
		CancellationToken cancellationToken = default) =>
		Results.Ok(await service.GetMasters(owner.GetOwnerKey(), cancellationToken));

	public static async Task<IResult> CreateMasterHandler(
		LocalKeyParam param,
		IMasterOwnerContext owner,
		ILocalSetupService service,
		CancellationToken cancellationToken = default)
	{
		await service.CreateMaster(
			param.LocalDatasetKey,
			owner.GetOwnerKey(),
			null,
			cancellationToken);
		return Results.Ok();
	}

	public static async Task<IResult> ConnectLocalHandler(
		ConnectLocalParam param,
		IMasterOwnerContext owner,
		ILocalSetupService service,
		CancellationToken cancellationToken = default) =>
		Results.Ok(await service.ConnectLocal(
			owner.GetOwnerKey(),
			param.MasterDatasetKey,
			param.LocalName,
			null,
			cancellationToken));

	public static async Task<IResult> DisconnectLocalHandler(
		LocalKeyParam param,
		ILocalSetupService service,
		CancellationToken cancellationToken = default)
	{
		await service.DisconnectLocal(param.LocalDatasetKey, cancellationToken);
		return Results.Ok();
	}

	public static async Task<IResult> DeleteMasterHandler(
		MasterKeyParam param,
		IMasterOwnerContext owner,
		ILocalSetupService service,
		CancellationToken cancellationToken = default)
	{
		await service.DeleteMaster(
			owner.GetOwnerKey(),
			param.MasterDatasetKey,
			cancellationToken);
		return Results.Ok();
	}
}
