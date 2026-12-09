namespace Parking.Api.Domain;

public sealed class PaymentRecord
{
    public Guid Id { get; init; }
    public Guid ParkingOrderId { get; init; }
    public Guid PspTransactionId { get; init; }
    public required string CheckoutUrl { get; init; }
    public string? GlobalTransactionId { get; set; }
    public string? PaymentMethod { get; set; }
    public decimal Amount { get; init; }
    public required string Currency { get; init; }
    public required string Status { get; set; }
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset UpdatedAt { get; set; }
}
