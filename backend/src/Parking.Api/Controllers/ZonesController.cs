using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Parking.Api.Contracts;
using Parking.Api.Data;

namespace Parking.Api.Controllers;

[ApiController]
[AllowAnonymous]
[Route("api/zones")]
public sealed class ZonesController(ParkingDbContext db) : ControllerBase
{
    [HttpGet]
    public Task<List<ZoneResponse>> List(CancellationToken ct) =>
        db.ParkingZones
            .Where(x => x.IsActive)
            .OrderBy(x => x.Name)
            .Select(x => new ZoneResponse(x.Id, x.Name, x.Description, x.PricePerHour, x.Currency,
                x.MinDurationMinutes, x.MaxDurationMinutes, x.DurationStepMinutes, x.BillingStartTime, x.BillingEndTime))
            .ToListAsync(ct);
}
