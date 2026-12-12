namespace Bank.Api.Mobile;

public enum QrPaymentStatus
{
    APPROVED, DECLINED, REJECTED_BY_USER
}

public sealed class QrPayment
{
    public Guid Id { get; init; }
    public required string Reference { get; init; }
    public Guid PayerAccountId { get; init; }
    public required string RecipientAccountNumber { get; init; }
    public decimal AmountRsd { get; init; }
    public QrPaymentStatus Status { get; init; }
    public string? GlobalTransactionId { get; init; }
    public DateTimeOffset? AcquirerTimestamp { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
}
