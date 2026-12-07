using Microsoft.EntityFrameworkCore;
using Psp.Api.Contracts;
using Psp.Api.Data;
using Psp.Api.Domain;
using Sep.Shared.Errors;

namespace Psp.Api.Services;

public class MerchantService(PspDbContext db)
{
    public async Task<MerchantProfileResponse> GetProfileAsync(Guid merchantId, CancellationToken ct) =>
        ToProfile(await FindAsync(merchantId, ct));

    public async Task<MerchantProfileResponse> UpdateUrlsAsync(
        Guid merchantId, UpdateMerchantUrlsRequest request, CancellationToken ct)
    {
        var errors = new Dictionary<string, string[]>();
        CheckHttpsUrl(errors, "successUrl", request.SuccessUrl);
        CheckHttpsUrl(errors, "failedUrl", request.FailedUrl);
        CheckHttpsUrl(errors, "errorUrl", request.ErrorUrl);
        if (!string.IsNullOrWhiteSpace(request.NotificationUrl))
            CheckHttpsUrl(errors, "notificationUrl", request.NotificationUrl);
        if (errors.Count > 0)
            throw new DomainException(400, "VALIDATION_FAILED", "Request validation failed.", errors);

        var merchant = await FindAsync(merchantId, ct);
        merchant.SuccessUrl = request.SuccessUrl.Trim();
        merchant.FailedUrl = request.FailedUrl.Trim();
        merchant.ErrorUrl = request.ErrorUrl.Trim();
        merchant.NotificationUrl = string.IsNullOrWhiteSpace(request.NotificationUrl) ? null : request.NotificationUrl.Trim();
        await db.SaveChangesAsync(ct);
        return ToProfile(merchant);
    }

    public Task<List<MerchantPaymentMethodResponse>> ListPaymentMethodsAsync(Guid merchantId, CancellationToken ct) =>
        db.MerchantPaymentMethods.AsNoTracking()
            .Where(m => m.MerchantId == merchantId)
            .OrderBy(m => m.PaymentMethodId)
            .Select(m => new MerchantPaymentMethodResponse(m.PaymentMethod.Code, m.PaymentMethod.Name, m.IsActive))
            .ToListAsync(ct);

    public async Task<MerchantPaymentMethodResponse> SetPaymentMethodActiveAsync(
        Guid merchantId, string code, bool isActive, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);

        // Lock all of the merchant's methods so a concurrent change cannot leave it without an active one.
        var current = await db.MerchantPaymentMethods
            .FromSql($"SELECT * FROM merchant_payment_methods WHERE merchant_id = {merchantId} FOR UPDATE")
            .Include(m => m.PaymentMethod)
            .ToListAsync(ct);

        var target = current.FirstOrDefault(m => string.Equals(m.PaymentMethod.Code, code, StringComparison.OrdinalIgnoreCase))
            ?? throw new DomainException(404, "NOT_FOUND", "Payment method is not part of the merchant's subscription.");

        target.IsActive = isActive;
        if (!current.Any(m => m.IsActive))
            throw new DomainException(409, "LAST_ACTIVE_METHOD", "The merchant must keep at least one active payment method.");

        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return new MerchantPaymentMethodResponse(target.PaymentMethod.Code, target.PaymentMethod.Name, target.IsActive);
    }

    private async Task<Merchant> FindAsync(Guid merchantId, CancellationToken ct) =>
        await db.Merchants.FirstOrDefaultAsync(m => m.Id == merchantId && m.IsActive, ct)
        ?? throw new DomainException(401, "UNAUTHORIZED", "Merchant not found or inactive.");

    private static void CheckHttpsUrl(Dictionary<string, string[]> errors, string field, string value)
    {
        if (!Uri.TryCreate(value.Trim(), UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps)
            errors[field] = ["Must be an absolute https URL."];
    }

    private static MerchantProfileResponse ToProfile(Merchant m) => new()
    {
        MerchantId = m.MerchantId,
        Name = m.Name,
        Email = m.Email,
        SuccessUrl = m.SuccessUrl,
        FailedUrl = m.FailedUrl,
        ErrorUrl = m.ErrorUrl,
        NotificationUrl = m.NotificationUrl,
    };
}
