namespace Parking.Api.Contracts;

public sealed record ZoneResponse(
    Guid Id,
    string Name,
    string Description,
    decimal PricePerHour,
    string Currency,
    int MinDurationMinutes,
    int MaxDurationMinutes,
    int DurationStepMinutes,
    TimeOnly BillingStartTime,
    TimeOnly BillingEndTime);
