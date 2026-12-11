using System.Text.Json;
using Psp.Api.Data;
using Psp.Api.Domain;

namespace Psp.Api.Notifications;

public record MerchantNotificationPayload(
    Guid TransactionId,
    string MerchantOrderId,
    string Status,
    decimal Amount,
    string Currency,
    string? PaymentMethod,
    string? GlobalTransactionId,
    DateTimeOffset OccurredAt);

public class TransactionCompletion(PspDbContext db)
{
    public void Complete(PspTransaction transaction, PspTransactionStatus status, DateTimeOffset now)
    {
        if (status is PspTransactionStatus.Created or PspTransactionStatus.Pending)
            throw new InvalidOperationException($"{status} is not a final transaction status.");
        transaction.TransitionTo(status, now);

        var payload = new MerchantNotificationPayload(
            transaction.Id,
            transaction.MerchantOrderId,
            status.ToString().ToUpperInvariant(),
            transaction.Amount,
            transaction.Currency,
            transaction.PaymentMethod,
            transaction.GlobalTransactionId,
            OccurredAt: now);

        db.MerchantNotifications.Add(new MerchantNotification
        {
            PspTransactionId = transaction.Id,
            Payload = JsonSerializer.Serialize(payload, JsonSerializerOptions.Web),
            NextAttemptAt = now,
            CreatedAt = now,
        });
    }
}
