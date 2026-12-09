using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Parking.Api.Contracts;
using Parking.Api.Services;

namespace Parking.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/parking/quote")]
public sealed class ParkingQuotesController(ParkingQuoteService quotes) : ControllerBase
{
    [HttpPost]
    public Task<ParkingQuoteResponse> Quote(ParkingQuoteRequest request, CancellationToken ct) =>
        quotes.QuoteAsync(request, ct);
}
