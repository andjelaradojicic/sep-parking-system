namespace Parking.Api.Contracts;

public sealed record PspNotificationRequest(
    Guid TransactionId,
    string MerchantOrderId,
    string Status,
    decimal Amount,
    string Currency,
    string? PaymentMethod,
    string? GlobalTransactionId,
    DateTimeOffset OccurredAt);
