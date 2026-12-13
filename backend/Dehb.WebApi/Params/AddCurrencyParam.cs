namespace Dehb.WebApi.Params;

/// <summary>
/// Binds currency creation metadata and its initial rate from one request body.
/// Accepts the permanent currency identity selected from the bundled catalog.
/// InitialRate supplies the protected fallback rate value.
/// The service validates precision and assigns the initial date.
/// The service supplies currency metadata and the initial rate identity.
/// Tracking is initialized by the currency service.
/// Both rows are committed together by the business operation.
/// This request does not change existing currency rates.
/// </summary>
public record AddCurrencyParam
{
	public required Guid CurrencyId { get; set; }

	public decimal InitialRate { get; set; }
}
