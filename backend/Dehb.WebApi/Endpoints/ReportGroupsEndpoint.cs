using Business.Contracts.Services;
using Business.Contracts.Services.Trees;
using Dehb.WebApi.Params;

namespace Dehb.WebApi.Endpoints;

/// <summary>
/// Report Groups operations for the local Postman host.
/// </summary>
internal static class ReportGroupsEndpoint
{
	public static async Task<IResult> GetTreeHandler(IReportGroupService service, CancellationToken cancellationToken = default) =>
		Results.Ok(await service.GetTree(cancellationToken));

	public static async Task<IResult> GetReportsTreeHandler(IReportGroupService service, CancellationToken cancellationToken = default) =>
		Results.Ok(await service.GetReportsTree(cancellationToken));

	public static async Task<IResult> GetAllGroupsHandler(IReportGroupService service, CancellationToken cancellationToken = default) =>
		Results.Ok(await service.GetAllGroups(cancellationToken));

	public static async Task<IResult> GetByIdHandler(
		Guid id,
		IReportGroupService service,
		CancellationToken cancellationToken = default) =>
		Results.Ok(await service.GetById(id, cancellationToken));

	public static async Task<IResult> AddHandler(
		GroupParam param,
		IReportGroupService service,
		CancellationToken cancellationToken = default) =>
		Results.Ok(await service.Add(param, cancellationToken));

	public static async Task<IResult> UpdateHandler(
		UpdateGroupParam param,
		IReportGroupService service,
		CancellationToken cancellationToken = default)
	{
		await service.Update(
			param.EntityId,
			param,
			cancellationToken);
		return Results.Ok();
	}

	public static async Task<IResult> DeleteHandler(
		DeleteParam param,
		IReportGroupService service,
		CancellationToken cancellationToken = default)
	{
		await service.Delete(param.EntityId, cancellationToken);
		return Results.Ok();
	}

	public static async Task<IResult> SetOrderHandler(
		SetOrderParam param,
		IReportGroupService service,
		CancellationToken cancellationToken = default)
	{
		await service.SetOrder(
			param.EntityId,
			param.Order,
			cancellationToken);
		return Results.Ok();
	}

	public static async Task<IResult> SetFavoriteStatusHandler(
		SetFavoriteStatusParam param,
		IReportGroupService service,
		CancellationToken cancellationToken = default)
	{
		await service.SetFavoriteStatus(
			param.EntityId,
			param.IsFavorite,
			cancellationToken);
		return Results.Ok();
	}

	public static async Task<IResult> MoveToAnotherParentHandler(
		MoveToAnotherParentParam param,
		IReportGroupService service,
		CancellationToken cancellationToken = default)
	{
		await service.MoveToAnotherParent(
			param.GroupId,
			param.ToParentId,
			cancellationToken);
		return Results.Ok();
	}

	public static async Task<IResult> CombineGroupsHandler(
		CombineGroupsParam param,
		IReportGroupService service,
		CancellationToken cancellationToken = default)
	{
		await service.CombineGroups(
			param.ToGroupId,
			param.FromGroupId,
			cancellationToken);
		return Results.Ok();
	}
}
