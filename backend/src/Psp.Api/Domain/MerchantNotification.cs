namespace Psp.Api.Domain;

public class MerchantNotification
{
    public Guid Id { get; set; }
    public Guid PspTransactionId { get; set; }
    public PspTransaction Transaction { get; set; } = null!;

    public required string Payload { get; set; }

    public MerchantNotificationStatus Status { get; set; } = MerchantNotificationStatus.Pending;
    public int Attempts { get; set; }
    public DateTimeOffset NextAttemptAt { get; set; }
    public DateTimeOffset? DeliveredAt { get; set; }
    public string? LastError { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}

public enum MerchantNotificationStatus
{
    Pending,
    Delivered,
    Failed,
}
