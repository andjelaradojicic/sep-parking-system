using System.IdentityModel.Tokens.Jwt;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Parking.Api.Contracts;
using Parking.Api.Services;
using Sep.Shared.Errors;

namespace Parking.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/parking/orders")]
public sealed class ParkingOrdersController(ParkingOrderService orders) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType<CreateParkingOrderResponse>(StatusCodes.Status201Created)]
    public async Task<ActionResult<CreateParkingOrderResponse>> Create(
        [FromHeader(Name = "Idempotency-Key")] Guid requestKey, CreateParkingOrderRequest request,
        CancellationToken ct)
    {
        if (requestKey == Guid.Empty)
            throw new DomainException(StatusCodes.Status400BadRequest, "VALIDATION_FAILED",
                "Idempotency-Key mora biti važeći UUID.");

        var userId = Guid.Parse(User.FindFirst(JwtRegisteredClaimNames.Sub)!.Value);
        return StatusCode(StatusCodes.Status201Created, await orders.CreateAsync(userId, requestKey, request, ct));
    }
}
