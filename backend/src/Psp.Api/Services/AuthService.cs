using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Psp.Api.Auth;
using Psp.Api.Contracts;
using Psp.Api.Data;
using Psp.Api.Domain;
using Sep.Shared.Errors;

namespace Psp.Api.Services;

public class AuthService(
    PspDbContext db,
    JwtTokenService jwt,
    IPasswordHasher<Admin> adminHasher,
    IPasswordHasher<Merchant> merchantHasher)
{
    public async Task<LoginResponse> LoginAdminAsync(AdminLoginRequest request, CancellationToken ct)
    {
        var admin = await db.Admins.AsNoTracking().FirstOrDefaultAsync(a => a.Username == request.Username, ct); 
        if (admin is null || !IsValid(adminHasher.VerifyHashedPassword(admin, admin.PasswordHash, request.Password)))
            throw InvalidCredentials();

        var (token, expiresAt) = jwt.Create(admin.Id, admin.Username, Roles.SuperAdmin);
        return new LoginResponse { AccessToken = token, ExpiresAt = expiresAt };
    }

    public async Task<LoginResponse> LoginMerchantAsync(MerchantLoginRequest request, CancellationToken ct)
    {
        var merchant = await db.Merchants.AsNoTracking().FirstOrDefaultAsync(m => m.MerchantId == request.MerchantId, ct);
        if (merchant is null || !merchant.IsActive || merchant.PasswordHash.Length == 0
            || !IsValid(merchantHasher.VerifyHashedPassword(merchant, merchant.PasswordHash, request.Password)))
            throw InvalidCredentials();

        var (token, expiresAt) = jwt.Create(merchant.Id, merchant.MerchantId, Roles.Merchant);
        return new LoginResponse { AccessToken = token, ExpiresAt = expiresAt, MustChangePassword = merchant.MustChangePassword };
    }

    public async Task ChangeMerchantPasswordAsync(Guid merchantId, ChangePasswordRequest request, CancellationToken ct)
    {
        var merchant = await db.Merchants.FirstOrDefaultAsync(m => m.Id == merchantId && m.IsActive, ct)
            ?? throw new DomainException(401, "UNAUTHORIZED", "Merchant not found or inactive.");

        if (!IsValid(merchantHasher.VerifyHashedPassword(merchant, merchant.PasswordHash, request.CurrentPassword)))
            throw ValidationError("currentPassword", "Current password is incorrect.");

        if (request.NewPassword == request.CurrentPassword)
            throw ValidationError("newPassword", "New password must be different from the current password.");

        merchant.PasswordHash = merchantHasher.HashPassword(merchant, request.NewPassword);
        merchant.MustChangePassword = false;
        await db.SaveChangesAsync(ct);
    }

    private static bool IsValid(PasswordVerificationResult result) =>
        result is PasswordVerificationResult.Success or PasswordVerificationResult.SuccessRehashNeeded;

    private static DomainException InvalidCredentials() =>
        new(401, "UNAUTHORIZED", "Invalid credentials.");

    private static DomainException ValidationError(string field, string message) =>
        new(400, "VALIDATION_FAILED", "Request validation failed.",
            new Dictionary<string, string[]> { [field] = [message] });
}
