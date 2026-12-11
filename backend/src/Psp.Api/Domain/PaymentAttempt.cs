namespace Psp.Api.Domain;

public class PaymentAttempt
{
    public Guid Id { get; set; }

    public Guid PspTransactionId { get; set; }
    public PspTransaction Transaction { get; set; } = null!;

    public required string Stan { get; set; }
    public DateTimeOffset PspTimestamp { get; set; }

    public Guid? BankPaymentId { get; set; }
    public string? PaymentUrl { get; set; }

    public PaymentAttemptStatus Status { get; set; } = PaymentAttemptStatus.Pending;
    public string? Anomaly { get; set; }

    public DateTimeOffset AttemptedAt { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
}

public enum PaymentAttemptStatus
{
    Pending,
    Approved,
    Declined,
    Error,
    Expired,
}
