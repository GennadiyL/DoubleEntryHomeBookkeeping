using Business.Contracts.Services;

namespace Dehb.WebApi.Endpoints;

/// <summary>
/// Currency Catalog operations for the local Postman host.
/// </summary>
internal static class CurrencyCatalogEndpoint
{
	public static async Task<IResult> GetAllHandler(ICurrencyCatalogService service, CancellationToken cancellationToken = default) =>
		Results.Ok(await service.GetAll(cancellationToken));

	public static async Task<IResult> GetByIdHandler(
		Guid id,
		ICurrencyCatalogService service,
		CancellationToken cancellationToken = default) =>
		Results.Ok(await service.GetById(id, cancellationToken));
}
