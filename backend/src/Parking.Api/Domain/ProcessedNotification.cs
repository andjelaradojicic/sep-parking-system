namespace Parking.Api.Domain;

public sealed class ProcessedNotification
{
    public Guid Id { get; init; }
    public Guid PspTransactionId { get; init; }
    public required string Status { get; init; }
    public DateTimeOffset ReceivedAt { get; init; }
}
