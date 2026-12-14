using Bank.Api.Accounts;
using Bank.Api.Data;
using Bank.Api.Data.Configurations;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Sep.Shared.Errors;
using Sep.Shared.Ips;

namespace Bank.Api.Mobile;

public sealed class QrPaymentService(BankDbContext db, TimeProvider clock, QrNotificationSender notifications)
{
    public async Task<QrPreviewResponse> PreviewAsync(string payload, CancellationToken ct)
    {
        var qr = await ParseAsync(payload, ct);
        var alreadyPaid = await db.QrPayments.AnyAsync(x => x.Reference == qr.Reference, ct);
        var account = qr.Account;

        return new QrPreviewResponse(qr.RecipientName, $"{account[..3]}-{account[3..16]}-{account[16..]}",
            qr.AmountRsd, "RSD", qr.PaymentCode, qr.Purpose, qr.Reference!, alreadyPaid);
    }

    public async Task<QrPayResponse> PayAsync(Guid customerId, string payload, bool confirm, CancellationToken ct)
    {
        var qr = await ParseAsync(payload, ct);
        if (await db.QrPayments.AnyAsync(x => x.Reference == qr.Reference, ct))
            throw AlreadyPaid();

        var payer = await db.Accounts.FirstOrDefaultAsync(x => x.OwnerCustomerId == customerId, ct)
            ?? throw new DomainException(404, "NOT_FOUND", "The customer has no account.");
        var status = !confirm ? QrPaymentStatus.REJECTED_BY_USER
            : payer.Balance - payer.ReservedAmount < qr.AmountRsd ? QrPaymentStatus.DECLINED
            : QrPaymentStatus.APPROVED;

        string? globalTransactionId = null;
        DateTimeOffset? acquirerTimestamp = null;
        if (status == QrPaymentStatus.APPROVED)
        {
            var recipient = await db.Accounts.SingleAsync(x => x.AccountNumber == qr.Account, ct);
            payer.Balance -= qr.AmountRsd;
            recipient.Balance += qr.AmountRsd;
            globalTransactionId = $"GTX-{Guid.NewGuid()}";
            acquirerTimestamp = clock.GetUtcNow();
            db.AccountMovements.AddRange(
                Movement(payer.Id, -qr.AmountRsd, AccountMovementType.DEBIT, globalTransactionId, acquirerTimestamp.Value),
                Movement(recipient.Id, qr.AmountRsd, AccountMovementType.CREDIT, globalTransactionId, acquirerTimestamp.Value));
        }

        var payment = new QrPayment
        {
            Id = Guid.NewGuid(),
            Reference = qr.Reference!,
            PayerAccountId = payer.Id,
            RecipientAccountNumber = qr.Account,
            AmountRsd = qr.AmountRsd,
            Status = status,
            GlobalTransactionId = globalTransactionId,
            AcquirerTimestamp = acquirerTimestamp,
            CreatedAt = clock.GetUtcNow(),
        };
        db.QrPayments.Add(payment);

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException
            { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: QrPaymentConfiguration.ReferenceIndex })
        {
            throw AlreadyPaid();
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new DomainException(409, "INVALID_STATE", "The account changed during the payment. Try again.");
        }

        await notifications.SendAsync(payment);
        return new QrPayResponse(status.ToString(), globalTransactionId, payer.Balance);
    }

    public async Task<QrPaymentStatusResponse> GetStatusAsync(string reference, CancellationToken ct) =>
        await db.QrPayments.AsNoTracking()
            .Where(x => x.Reference == reference)
            .Select(x => new QrPaymentStatusResponse(x.Reference, x.Status.ToString(), x.GlobalTransactionId,
                x.AcquirerTimestamp, x.AmountRsd))
            .FirstOrDefaultAsync(ct)
        ?? throw new DomainException(404, "NOT_FOUND", "QR payment not found.");

    private async Task<IpsQrData> ParseAsync(string payload, CancellationToken ct)
    {
        var result = IpsQrCode.Parse(payload);
        var errors = result.Errors.GroupBy(e => e.Code).ToDictionary(g => g.Key, g => g.Select(e => e.Message).ToArray());

        if (result.Data is { Reference: null })
            errors["QR_MISSING_TAG"] = ["Tag 'RO' is required for payment."];
        if (result.Data is not null && !await db.Accounts.AnyAsync(x => x.AccountNumber == result.Data.Account, ct))
            errors["QR_RECIPIENT_UNKNOWN"] = ["Recipient account does not exist in this bank."];

        if (errors.Count > 0)
            throw new DomainException(400, "QR_INVALID", "The QR payload is invalid.", errors);
        return result.Data!;
    }

    private static DomainException AlreadyPaid() =>
        new(409, "QR_ALREADY_PAID", "This QR code has already been processed.");

    private static AccountMovement Movement(Guid accountId, decimal amount, AccountMovementType type,
        string globalTransactionId, DateTimeOffset createdAt) => new()
    {
        Id = Guid.NewGuid(),
        AccountId = accountId,
        Amount = amount,
        Type = type,
        GlobalTransactionId = globalTransactionId,
        CreatedAt = createdAt
    };
}
