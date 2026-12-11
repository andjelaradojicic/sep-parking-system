using Microsoft.EntityFrameworkCore;
using Psp.Api.Contracts;
using Psp.Api.Data;
using Psp.Api.Domain;
using Psp.Api.Payments;
using Sep.Shared.Errors;

namespace Psp.Api.Services;

public class CheckoutService(PspDbContext db, PaymentMethodProviderRegistry providers)
{
    public async Task<CheckoutResponse> GetAsync(Guid transactionId, CancellationToken ct)
    {
        var transaction = await db.Transactions.AsNoTracking()
            .Include(t => t.Merchant)
            .FirstOrDefaultAsync(t => t.Id == transactionId && t.Merchant.IsActive, ct)
            ?? throw new DomainException(404, "NOT_FOUND", "Transaction not found.");

        if (!transaction.IsFinal && transaction.ExpiresAt < DateTimeOffset.UtcNow)
            throw new DomainException(410, "TRANSACTION_EXPIRED", "Transaction has expired.");

        var methods = await db.MerchantPaymentMethods.AsNoTracking()
            .Where(m => m.MerchantId == transaction.MerchantId && m.IsActive && m.PaymentMethod.IsAvailable)
            .OrderBy(m => m.PaymentMethodId)
            .Select(m => new CheckoutMethod(m.PaymentMethod.Code, m.PaymentMethod.Name))
            .ToListAsync(ct);

        return new CheckoutResponse
        {
            TransactionId = transaction.Id,
            MerchantName = transaction.Merchant.Name,
            Amount = transaction.Amount,
            Currency = transaction.Currency,
            Description = transaction.Description,
            Status = transaction.Status.ToString().ToUpperInvariant(),
            SelectedMethod = transaction.PaymentMethod,
            AvailableMethods = methods,
            ExpiresAt = transaction.ExpiresAt,
        };
    }

    public async Task<CheckoutStatusResponse> GetStatusAsync(Guid transactionId, CancellationToken ct)
    {
        var transaction = await db.Transactions.AsNoTracking()
            .Include(t => t.Merchant)
            .FirstOrDefaultAsync(t => t.Id == transactionId, ct)
            ?? throw new DomainException(404, "NOT_FOUND", "Transaction not found.");

        var baseUrl = transaction.Status switch
        {
            PspTransactionStatus.Succeeded => transaction.Merchant.SuccessUrl,
            PspTransactionStatus.Failed => transaction.Merchant.FailedUrl,
            PspTransactionStatus.Error or PspTransactionStatus.Expired => transaction.Merchant.ErrorUrl,
            _ => null,
        };

        var redirectUrl = baseUrl is null
            ? null
            : $"{baseUrl}{(baseUrl.Contains('?') ? '&' : '?')}orderId={Uri.EscapeDataString(transaction.MerchantOrderId)}";

        return new CheckoutStatusResponse(transaction.Status.ToString().ToUpperInvariant(), redirectUrl);
    }

    public async Task<QrCheckoutResponse> StartQrAsync(Guid transactionId, CancellationToken ct)
    {
        var transaction = await LoadForPaymentAsync(transactionId, ct);

        if (transaction.Status == PspTransactionStatus.Pending)
            return await ExistingQrAsync(transaction, ct);

        var qrActive = await db.MerchantPaymentMethods.AnyAsync(m =>
            m.MerchantId == transaction.MerchantId && m.IsActive
            && m.PaymentMethod.IsAvailable && m.PaymentMethod.Code == QrProvider.MethodCode, ct);
        if (!qrActive)
            throw new DomainException(409, "METHOD_NOT_ACTIVE", "QR payment is not active for this merchant.");

        await providers.Get(QrProvider.MethodCode).StartAsync(transaction, ct);
        transaction.PaymentMethod = QrProvider.MethodCode;
        transaction.TransitionTo(PspTransactionStatus.Pending, DateTimeOffset.UtcNow);

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            // A concurrent request started a payment first (unique qr_payment_data or xmin conflict).
            db.ChangeTracker.Clear();
            transaction = await LoadForPaymentAsync(transactionId, ct);
        }

        return await ExistingQrAsync(transaction, ct);
    }

    private async Task<PspTransaction> LoadForPaymentAsync(Guid transactionId, CancellationToken ct)
    {
        var transaction = await db.Transactions
            .Include(t => t.Merchant)
            .FirstOrDefaultAsync(t => t.Id == transactionId && t.Merchant.IsActive, ct)
            ?? throw new DomainException(404, "NOT_FOUND", "Transaction not found.");

        if (transaction.IsFinal)
            throw new DomainException(409, "INVALID_STATE", "Transaction is already completed.");
        if (transaction.ExpiresAt < DateTimeOffset.UtcNow)
            throw new DomainException(410, "TRANSACTION_EXPIRED", "Transaction has expired.");
        if (transaction.Status == PspTransactionStatus.Pending && transaction.PaymentMethod != QrProvider.MethodCode)
            throw new DomainException(409, "METHOD_LOCKED", "Payment was already started with another method.");

        return transaction;
    }

    private async Task<QrCheckoutResponse> ExistingQrAsync(PspTransaction transaction, CancellationToken ct)
    {
        var qr = await db.QrPayments.AsNoTracking().FirstAsync(q => q.PspTransactionId == transaction.Id, ct);
        var account = transaction.Merchant.BankAccountNumber!;

        return new QrCheckoutResponse
        {
            Payload = qr.QrPayload,
            QrImagePngBase64 = QrProvider.ToPngBase64(qr.QrPayload),
            RecipientName = transaction.Merchant.RecipientName!,
            RecipientAccount = $"{account[..3]}-{account[3..16]}-{account[16..]}",
            OriginalAmount = qr.OriginalAmount,
            OriginalCurrency = qr.OriginalCurrency,
            ExchangeRate = qr.ExchangeRate,
            AmountRsd = qr.AmountRsd,
            ExpiresAt = qr.ExpiresAt,
        };
    }
}
