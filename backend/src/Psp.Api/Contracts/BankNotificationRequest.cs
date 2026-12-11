namespace Psp.Api.Contracts;

public record BankNotificationRequest(
    string Type,
    string? Stan,
    DateTimeOffset? PspTimestamp,
    Guid? PaymentId,
    string? Reference,
    string Status,
    string? GlobalTransactionId,
    DateTimeOffset? AcquirerTimestamp,
    decimal Amount,
    string Currency);

public record BankNotificationResponse(bool Accepted);
