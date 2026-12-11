namespace Parking.Api.Domain;

public sealed class ParkingSession
{
    public Guid Id { get; init; }
    public Guid ParkingOrderId { get; init; }
    public Guid UserId { get; init; }
    public Guid VehicleId { get; init; }
    public Guid ParkingZoneId { get; init; }
    public DateTimeOffset StartsAt { get; init; }
    public DateTimeOffset ExpiresAt { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
}
