using Business.Contracts.Services;
using Business.Contracts.Services.Reports;
using Dehb.WebApi.Params;

namespace Dehb.WebApi.Endpoints;

/// <summary>
/// Reports operations for the local Postman host.
/// </summary>
internal static class ReportsEndpoint
{
	public static async Task<IResult> GetByIdHandler(
		Guid id,
		IReportService service,
		CancellationToken cancellationToken = default) =>
		Results.Ok(await service.GetById(id, cancellationToken));

	public static async Task<IResult> AddHandler(
		ReportParam param,
		IReportService service,
		CancellationToken cancellationToken = default) =>
		Results.Ok(await service.Add(param, cancellationToken));

	public static async Task<IResult> UpdateHandler(
		UpdateReportParam param,
		IReportService service,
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
		IReportService service,
		CancellationToken cancellationToken = default)
	{
		await service.Delete(param.EntityId, cancellationToken);
		return Results.Ok();
	}

	public static async Task<IResult> SetOrderHandler(
		SetOrderParam param,
		IReportService service,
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
		IReportService service,
		CancellationToken cancellationToken = default)
	{
		await service.SetFavoriteStatus(
			param.EntityId,
			param.IsFavorite,
			cancellationToken);
		return Results.Ok();
	}

	public static async Task<IResult> MoveToAnotherGroupHandler(
		MoveToAnotherGroupParam param,
		IReportService service,
		CancellationToken cancellationToken = default)
	{
		await service.MoveToAnotherGroup(
			param.EntityId,
			param.ToGroupId,
			cancellationToken);
		return Results.Ok();
	}

	public static async Task<IResult> CombineElementsHandler(
		CombineElementsParam param,
		IReportService service,
		CancellationToken cancellationToken = default)
	{
		await service.CombineElements(
			param.ToElementId,
			param.FromElementId,
			cancellationToken);
		return Results.Ok();
	}
}
