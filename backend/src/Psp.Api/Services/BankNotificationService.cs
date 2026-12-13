using Microsoft.EntityFrameworkCore;
using Psp.Api.Contracts;
using Psp.Api.Data;
using Psp.Api.Domain;
using Psp.Api.Notifications;
using Sep.Shared.Errors;

namespace Psp.Api.Services;

public class BankNotificationService(
    PspDbContext db,
    TransactionCompletion completion,
    ILogger<BankNotificationService> logger)
{
    private static readonly Dictionary<string, (PspTransactionStatus Transaction, PaymentAttemptStatus Attempt)> Statuses = new()
    {
        ["APPROVED"] = (PspTransactionStatus.Succeeded, PaymentAttemptStatus.Approved),
        ["DECLINED"] = (PspTransactionStatus.Failed, PaymentAttemptStatus.Declined),
        ["REJECTED_BY_USER"] = (PspTransactionStatus.Failed, PaymentAttemptStatus.Declined),
        ["ERROR"] = (PspTransactionStatus.Error, PaymentAttemptStatus.Error),
        ["EXPIRED"] = (PspTransactionStatus.Expired, PaymentAttemptStatus.Expired),
    };

    public async Task ProcessAsync(BankNotificationRequest notification, CancellationToken ct)
    {
        if (notification.Type is not ("CARD" or "QR"))
            throw new DomainException(400, "VALIDATION_FAILED", $"Notification type '{notification.Type}' is not supported.");
        if (notification.Type == "CARD" && (notification.Stan is null || notification.PspTimestamp is null))
            throw new DomainException(400, "VALIDATION_FAILED", "Card notification needs stan and pspTimestamp.");
        if (notification.Type == "QR" && notification.Reference is null)
            throw new DomainException(400, "VALIDATION_FAILED", "QR notification needs reference.");
        if (!Statuses.TryGetValue(notification.Status, out var status))
            throw new DomainException(400, "VALIDATION_FAILED", $"Unsupported bank status '{notification.Status}'.");

        Task Apply() => notification.Type == "QR"
            ? ApplyQrAsync(notification, status.Transaction, ct)
            : ApplyAsync(notification, status, ct);

        try
        {
            await Apply();
        }
        catch (DbUpdateException)
        {
            db.ChangeTracker.Clear();
            await Apply();
        }
    }

    private async Task ApplyQrAsync(BankNotificationRequest notification, PspTransactionStatus status,
        CancellationToken ct)
    {
        var qr = await db.QrPayments
            .Include(q => q.Transaction)
            .FirstOrDefaultAsync(q => q.Reference == notification.Reference, ct)
            ?? throw new DomainException(404, "NOT_FOUND", "QR payment not found.");

        var transaction = qr.Transaction;
        if (transaction.IsFinal)
        {
            if (transaction.Status != status)
                logger.LogWarning("Anomaly for transaction {TransactionId}: bank reported QR {BankStatus}, transaction was already {Status}",
                    transaction.Id, notification.Status, transaction.Status);
            return;
        }

        if (notification.Amount != qr.AmountRsd || notification.Currency != "RSD")
        {
            logger.LogWarning("Bank reported {Amount} {Currency} for QR transaction {TransactionId} ({Expected} RSD)",
                notification.Amount, notification.Currency, transaction.Id, qr.AmountRsd);
            status = PspTransactionStatus.Error;
        }

        transaction.GlobalTransactionId = notification.GlobalTransactionId;
        transaction.AcquirerTimestamp = notification.AcquirerTimestamp;
        completion.Complete(transaction, status, DateTimeOffset.UtcNow);

        await db.SaveChangesAsync(ct);
        logger.LogInformation("Transaction {TransactionId} completed as {Status} by QR bank notification",
            transaction.Id, status);
    }

    private async Task ApplyAsync(BankNotificationRequest notification,
        (PspTransactionStatus Transaction, PaymentAttemptStatus Attempt) status, CancellationToken ct)
    {
        var attempt = await db.PaymentAttempts
            .Include(a => a.Transaction)
            .FirstOrDefaultAsync(a => a.Stan == notification.Stan && a.PspTimestamp == notification.PspTimestamp, ct)
            ?? throw new DomainException(404, "NOT_FOUND", "Card payment attempt not found.");

        if (notification.PaymentId is { } paymentId && paymentId != attempt.BankPaymentId)
            throw new DomainException(400, "ORDER_MISMATCH", "Payment does not belong to the card payment attempt.");

        var transaction = attempt.Transaction;
        var now = DateTimeOffset.UtcNow;

        if (transaction.IsFinal)
        {
            if (transaction.Status != status.Transaction && attempt.Anomaly is null)
            {
                attempt.Anomaly = $"Bank reported {notification.Status} at {now:O}, transaction was already {transaction.Status}.";
                logger.LogWarning("Anomaly for transaction {TransactionId}: {Anomaly}", transaction.Id, attempt.Anomaly);
                await db.SaveChangesAsync(ct);
            }
            return;
        }

        var finalStatus = status.Transaction;
        if (notification.Amount != transaction.Amount || notification.Currency != transaction.Currency)
        {
            logger.LogWarning("Bank reported {Amount} {Currency} for transaction {TransactionId} ({Expected} {ExpectedCurrency})",
                notification.Amount, notification.Currency, transaction.Id, transaction.Amount, transaction.Currency);
            finalStatus = PspTransactionStatus.Error;
        }

        attempt.Status = finalStatus == PspTransactionStatus.Error ? PaymentAttemptStatus.Error : status.Attempt;
        attempt.CompletedAt = now;
        transaction.GlobalTransactionId = notification.GlobalTransactionId;
        transaction.AcquirerTimestamp = notification.AcquirerTimestamp;
        completion.Complete(transaction, finalStatus, now);

        await db.SaveChangesAsync(ct);
        logger.LogInformation("Transaction {TransactionId} completed as {Status} by bank notification",
            transaction.Id, finalStatus);
    }
}
