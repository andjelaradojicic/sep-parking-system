namespace Parking.Api.Contracts;

public sealed record ParkingQuoteRequest(Guid ZoneId, int DurationMinutes);

public sealed record ParkingQuoteResponse(decimal Amount, string Currency);
