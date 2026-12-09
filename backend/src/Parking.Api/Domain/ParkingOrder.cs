using Sep.Shared.Errors;

namespace Parking.Api.Domain;

public enum ParkingOrderStatus
{
    PENDING_PAYMENT,
    PAID,
    PAYMENT_FAILED,
    PAYMENT_ERROR,
    EXPIRED
}

public sealed class ParkingOrder
{
    public ParkingOrder(DateTimeOffset createdAt)
    {
        CreatedAt = createdAt;
        UpdatedAt = createdAt;
    }

    public Guid Id { get; init; }
    public Guid RequestKey { get; init; }
    public required string MerchantOrderId { get; init; }
    public Guid UserId { get; init; }
    public Guid VehicleId { get; init; }
    public Guid ParkingZoneId { get; init; }
    public int DurationMinutes { get; init; }
    public decimal Amount { get; init; }
    public required string Currency { get; init; }
    public ParkingOrderStatus Status { get; private set; } = ParkingOrderStatus.PENDING_PAYMENT;
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public PaymentRecord? Payment { get; private set; }

    public void TransitionTo(ParkingOrderStatus next, DateTimeOffset now)
    {
        if (next == Status) return;

        if (Status != ParkingOrderStatus.PENDING_PAYMENT ||
            next is not (ParkingOrderStatus.PAID or ParkingOrderStatus.PAYMENT_FAILED
                or ParkingOrderStatus.PAYMENT_ERROR or ParkingOrderStatus.EXPIRED))
            throw new DomainException(StatusCodes.Status409Conflict, "INVALID_STATE",
                "Promena statusa parking naloga nije dozvoljena.");

        Status = next;
        UpdatedAt = now;
    }
}
