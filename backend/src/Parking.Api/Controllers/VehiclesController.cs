using System.IdentityModel.Tokens.Jwt;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Parking.Api.Contracts;
using Parking.Api.Services;

namespace Parking.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/vehicles")]
public sealed class VehiclesController(VehicleService vehicles) : ControllerBase
{
    private Guid UserId => Guid.Parse(User.FindFirst(JwtRegisteredClaimNames.Sub)!.Value);

    [HttpGet]
    public Task<List<VehicleResponse>> List(CancellationToken ct) =>
        vehicles.ListAsync(UserId, ct);

    [HttpPost]
    [ProducesResponseType<VehicleResponse>(StatusCodes.Status201Created)]
    public async Task<ActionResult<VehicleResponse>> Add(AddVehicleRequest request, CancellationToken ct) =>
        StatusCode(StatusCodes.Status201Created, await vehicles.AddAsync(UserId, request, ct));

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await vehicles.DeleteAsync(UserId, id, ct);
        return NoContent();
    }
}
