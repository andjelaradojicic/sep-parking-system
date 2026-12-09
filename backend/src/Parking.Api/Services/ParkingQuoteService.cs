using Microsoft.EntityFrameworkCore;
using Parking.Api.Contracts;
using Parking.Api.Data;
using Parking.Api.Domain;
using Sep.Shared.Errors;

namespace Parking.Api.Services;

public sealed class ParkingQuoteService(ParkingDbContext db, TimeProvider clock)
{
    private static readonly TimeZoneInfo BillingTimeZone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Belgrade");

    public async Task<ParkingQuoteResponse> QuoteAsync(ParkingQuoteRequest request, CancellationToken ct)
    {
        var zone = await db.ParkingZones.AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == request.ZoneId && x.IsActive, ct)
            ?? throw Violation("Izabrana parking zona nije dostupna.");

        return Calculate(zone, request.DurationMinutes, clock.GetUtcNow());
    }

    public static ParkingQuoteResponse Calculate(ParkingZone zone, int durationMinutes, DateTimeOffset now)
    {
        if (durationMinutes < zone.MinDurationMinutes || durationMinutes > zone.MaxDurationMinutes)
            throw Violation($"Izaberi trajanje od {zone.MinDurationMinutes} do {zone.MaxDurationMinutes} minuta.");

        if (durationMinutes % zone.DurationStepMinutes != 0)
            throw Violation($"Trajanje mora biti deljivo sa {zone.DurationStepMinutes} minuta.");

        var localNow = TimeZoneInfo.ConvertTime(now, BillingTimeZone).DateTime;
        var opening = localNow.Date.Add(zone.BillingStartTime.ToTimeSpan());
        var closing = localNow.Date.Add(zone.BillingEndTime.ToTimeSpan());

        if (closing < opening)
        {
            if (localNow < closing)
                opening = opening.AddDays(-1);
            else
                closing = closing.AddDays(1);
        }

        if (localNow < opening || localNow >= closing)
            throw Violation("Parking se može kupiti samo unutar radnog vremena naplate.");

        var localEnd = TimeZoneInfo.ConvertTime(now.AddMinutes(durationMinutes), BillingTimeZone).DateTime;
        if (localEnd > closing)
            throw Violation("Kraj parkiranja ne može biti posle kraja radnog vremena naplate.");

        var amount = Math.Round(zone.PricePerHour * durationMinutes / 60m, 2, MidpointRounding.AwayFromZero);
        return new ParkingQuoteResponse(amount, zone.Currency);
    }

    private static DomainException Violation(string reason) =>
        new(StatusCodes.Status400BadRequest, "ZONE_RULE_VIOLATION", reason);
}
