using System.ComponentModel.DataAnnotations;
using System.IdentityModel.Tokens.Jwt;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Parking.Api.Contracts;
using Parking.Api.Services;

namespace Parking.Api.Controllers;

[ApiController]
[Authorize]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[Route("api/parking")]
public sealed class ParkingReadController(ParkingReadService parking) : ControllerBase
{
    private Guid UserId => Guid.Parse(User.FindFirst(JwtRegisteredClaimNames.Sub)!.Value);

    [HttpGet("orders/by-merchant-order/{merchantOrderId}")]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public Task<ParkingOrderStatusResponse> GetOrder([StringLength(64)] string merchantOrderId, CancellationToken ct) =>
        parking.GetOrderStatusAsync(UserId, merchantOrderId, ct);

    [HttpGet("sessions/active")]
    public Task<ActiveParkingSessionResponse[]> GetActiveSessions(CancellationToken ct) =>
        parking.GetActiveSessionsAsync(UserId, ct);

    [HttpGet("history")]
    public Task<ParkingHistoryResponse> GetHistory(CancellationToken ct,
        [FromQuery, Range(1, 1_000_000)] int page = 1) =>
        parking.GetHistoryAsync(UserId, page, ct);
}
