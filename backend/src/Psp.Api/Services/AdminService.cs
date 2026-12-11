using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Psp.Api.Contracts;
using Psp.Api.Data;
using Psp.Api.Domain;
using Psp.Api.Notifications;
using Sep.Shared.Errors;

namespace Psp.Api.Services;

public class AdminService(
    PspDbContext db, IPasswordHasher<Merchant> merchantHasher, NotificationSecretProtector notificationSecrets)
{
    private const string PasswordAlphabet = "ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnpqrstuvwxyz23456789";

    public async Task<List<MerchantSummaryResponse>> ListMerchantsAsync(CancellationToken ct)
    {
        var merchants = await db.Merchants.AsNoTracking()
            .Include(m => m.PaymentMethods).ThenInclude(p => p.PaymentMethod)
            .OrderBy(m => m.CreatedAt)
            .ToListAsync(ct);

        return merchants.Select(ToSummary).ToList();
    }

    public Task<List<PaymentMethodResponse>> ListPaymentMethodsAsync(CancellationToken ct) =>
        db.PaymentMethods.AsNoTracking()
            .OrderBy(p => p.Id)
            .Select(p => new PaymentMethodResponse(p.Code, p.Name, p.IsAvailable))
            .ToListAsync(ct);

    public async Task<CreateMerchantResponse> CreateMerchantAsync(CreateMerchantRequest request, CancellationToken ct)
    {
        var methods = await ResolveMethodsAsync(request.PaymentMethodCodes, "paymentMethodCodes", ct);

        var email = request.Email.Trim();
        if (await db.Merchants.AnyAsync(m => m.Email.ToLower() == email.ToLower(), ct))
            throw ValidationError("email", "A merchant with this email already exists.");

        var merchantId = await GenerateMerchantIdAsync(ct);
        var initialPassword = RandomNumberGenerator.GetString(PasswordAlphabet, 16);
        var apiKey = Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(32));
        var notificationSecret = NotificationSecretProtector.NewSecret();

        var merchant = new Merchant
        {
            MerchantId = merchantId,
            Name = request.Name.Trim(),
            Email = email,
            ApiKeyHash = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(apiKey))),
            PasswordHash = "",
            MustChangePassword = true,
            // The merchant sets the return URLs in the merchant portal.
            SuccessUrl = "",
            FailedUrl = "",
            ErrorUrl = "",
            NotificationSecretEncrypted = notificationSecrets.Protect(notificationSecret),
            IsActive = true,
            CreatedAt = DateTimeOffset.UtcNow,
        };
        merchant.PasswordHash = merchantHasher.HashPassword(merchant, initialPassword);
        foreach (var method in methods)
            merchant.PaymentMethods.Add(new MerchantPaymentMethod { PaymentMethodId = method.Id, IsActive = true });

        db.Merchants.Add(merchant);
        await db.SaveChangesAsync(ct);

        return new CreateMerchantResponse(merchantId, initialPassword, apiKey, notificationSecret);
    }

    public async Task<MerchantSummaryResponse> UpdateSubscriptionAsync(
        string merchantId, UpdateSubscriptionRequest request, CancellationToken ct)
    {
        var methods = await ResolveMethodsAsync(request.Codes, "codes", ct);

        await using var tx = await db.Database.BeginTransactionAsync(ct);

        var merchant = await db.Merchants.FirstOrDefaultAsync(m => m.MerchantId == merchantId, ct)
            ?? throw new DomainException(404, "NOT_FOUND", "Merchant not found.");

        // Lock the merchant's methods so a concurrent change cannot leave it without an active one.
        var current = await db.MerchantPaymentMethods
            .FromSql($"SELECT * FROM merchant_payment_methods WHERE merchant_id = {merchant.Id} FOR UPDATE")
            .ToListAsync(ct);

        var wanted = methods.Select(m => m.Id).ToHashSet();
        db.MerchantPaymentMethods.RemoveRange(current.Where(c => !wanted.Contains(c.PaymentMethodId)));

        var kept = current.Where(c => wanted.Contains(c.PaymentMethodId)).ToList();
        foreach (var id in wanted.Except(kept.Select(c => c.PaymentMethodId)))
        {
            var added = new MerchantPaymentMethod { MerchantId = merchant.Id, PaymentMethodId = id, IsActive = true };
            db.MerchantPaymentMethods.Add(added);
            kept.Add(added);
        }

        if (!kept.Any(c => c.IsActive))
            throw new DomainException(409, "LAST_ACTIVE_METHOD", "The merchant must keep at least one active payment method.");

        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        var updated = await db.Merchants.AsNoTracking()
            .Include(m => m.PaymentMethods).ThenInclude(p => p.PaymentMethod)
            .FirstAsync(m => m.Id == merchant.Id, ct);
        return ToSummary(updated);
    }

    private async Task<List<PaymentMethod>> ResolveMethodsAsync(string[] codes, string field, CancellationToken ct)
    {
        var normalized = codes.Select(c => c.Trim().ToUpperInvariant()).Distinct().ToList();
        var methods = await db.PaymentMethods.AsNoTracking()
            .Where(p => normalized.Contains(p.Code) && p.IsAvailable)
            .ToListAsync(ct);

        var unknown = normalized.Except(methods.Select(m => m.Code)).ToList();
        if (unknown.Count > 0)
            throw ValidationError(field, $"Unknown or unavailable payment methods: {string.Join(", ", unknown)}.");

        return methods;
    }

    private async Task<string> GenerateMerchantIdAsync(CancellationToken ct)
    {
        while (true)
        {
            var id = $"MRC-{Convert.ToHexString(RandomNumberGenerator.GetBytes(4))}";
            if (!await db.Merchants.AnyAsync(m => m.MerchantId == id, ct))
                return id;
        }
    }

    private static MerchantSummaryResponse ToSummary(Merchant m) => new()
    {
        MerchantId = m.MerchantId,
        Name = m.Name,
        Email = m.Email,
        IsActive = m.IsActive,
        MustChangePassword = m.MustChangePassword,
        CreatedAt = m.CreatedAt,
        PaymentMethods = m.PaymentMethods
            .OrderBy(p => p.PaymentMethodId)
            .Select(p => new MerchantPaymentMethodResponse(p.PaymentMethod.Code, p.PaymentMethod.Name, p.IsActive))
            .ToList(),
    };

    private static DomainException ValidationError(string field, string message) =>
        new(400, "VALIDATION_FAILED", "Request validation failed.",
            new Dictionary<string, string[]> { [field] = [message] });
}
