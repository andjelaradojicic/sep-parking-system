using Bank.Api.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Sep.Shared.Errors;

namespace Bank.Api.Mobile;

public sealed class MobileAccountService(
    BankDbContext db,
    IPasswordHasher<BankCustomer> hasher,
    MobileTokenService tokens)
{
    public async Task<MobileLoginResponse> LoginAsync(MobileLoginRequest request, CancellationToken ct)
    {
        var customer = await db.BankCustomers.AsNoTracking()
            .SingleOrDefaultAsync(x => x.Username == request.Username, ct);
        if (customer is null || hasher.VerifyHashedPassword(customer, customer.PasswordHash, request.Password)
                is not (PasswordVerificationResult.Success or PasswordVerificationResult.SuccessRehashNeeded))
            throw new DomainException(401, "UNAUTHORIZED", "Invalid credentials.");

        var (token, expiresAt) = tokens.Create(customer);
        return new MobileLoginResponse(token, expiresAt, customer.FullName);
    }

    public async Task<MobileAccountResponse> GetAccountAsync(Guid customerId, CancellationToken ct) =>
        await db.Accounts.AsNoTracking()
            .Where(x => x.OwnerCustomerId == customerId)
            .Select(x => new MobileAccountResponse(x.AccountNumber, x.OwnerName, x.Currency,
                x.Balance, x.Balance - x.ReservedAmount))
            .FirstOrDefaultAsync(ct)
        ?? throw new DomainException(404, "NOT_FOUND", "The customer has no account.");
}
