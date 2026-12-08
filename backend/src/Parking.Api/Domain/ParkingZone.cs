namespace Parking.Api.Domain;

public class ParkingZone
{
    public Guid Id { get; init; }
    public required string Name { get; init; }
    public required string Description { get; init; }
    public decimal PricePerHour { get; init; }
    public required string Currency { get; init; }
    public int MinDurationMinutes { get; init; }
    public int MaxDurationMinutes { get; init; }
    public int DurationStepMinutes { get; init; }
    public TimeOnly BillingStartTime { get; init; }
    public TimeOnly BillingEndTime { get; init; }
    public bool IsActive { get; init; }
}
