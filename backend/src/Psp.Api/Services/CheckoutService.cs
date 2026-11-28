using Microsoft.EntityFrameworkCore;
using Psp.Api.Contracts;
using Psp.Api.Data;
using Psp.Api.Domain;
using Sep.Shared.Errors;

namespace Psp.Api.Services;

public class CheckoutService(PspDbContext db)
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
}
