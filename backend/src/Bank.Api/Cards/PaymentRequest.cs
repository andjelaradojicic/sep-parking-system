namespace Bank.Api.Cards;

public enum PaymentRequestStatus
{
    CREATED, APPROVED, DECLINED, ERROR, EXPIRED
}

public sealed class PaymentRequest
{
    public Guid Id { get; init; }
    public Guid PaymentId { get; init; }
    public required string BankMerchantId { get; init; }
    public required string Stan { get; init; }
    public DateTimeOffset PspTimestamp { get; init; }
    public decimal Amount { get; init; }
    public required string Currency { get; init; }
    public required string ReturnUrl { get; init; }
    public DateTimeOffset ExpiresAt { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public PaymentRequestStatus Status { get; set; } = PaymentRequestStatus.CREATED;
    public bool AttemptUsed { get; set; }
    public string? GlobalTransactionId { get; set; }
    public DateTimeOffset? AcquirerTimestamp { get; set; }
    public decimal? AmountRsd { get; set; }
    public decimal? ExchangeRate { get; set; }
    public string? CardLast4 { get; set; }
    public CardScheme? CardScheme { get; set; }
    public string? DeclineReason { get; set; }
    public DateTimeOffset? NotificationDueAt { get; set; }
    public int NotificationAttempts { get; set; }
}
