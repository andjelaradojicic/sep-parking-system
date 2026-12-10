using Bank.Api.ExchangeRates;
using Microsoft.AspNetCore.Mvc;
using Sep.Shared.Security;

namespace Bank.Api.Controllers;

[ApiController]
[Route("api/exchange-rates")]
[RequireHmac("Bank:HmacSecret")]
public class ExchangeRatesController(ExchangeRateService rates) : ControllerBase
{
    [HttpGet("{currency}")]
    public Task<ExchangeRateResponse> Get(string currency, CancellationToken ct) =>
        rates.GetRateToRsdAsync(currency, ct);
}
