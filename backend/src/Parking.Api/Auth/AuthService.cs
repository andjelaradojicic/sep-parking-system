using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Parking.Api.Contracts;
using Parking.Api.Data;
using Parking.Api.Data.Configurations;
using Parking.Api.Domain;
using Sep.Shared.Errors;

namespace Parking.Api.Auth;

public sealed class AuthService(
    ParkingDbContext db,
    IPasswordHasher<ParkingUser> passwords,
    ParkingJwt jwt)
{
    public async Task RegisterAsync(RegisterRequest request, CancellationToken ct)
    {
        var user = new ParkingUser
        {
            Id = Guid.NewGuid(),
            Email = NormalizeEmail(request.Email),
            CreatedAt = DateTimeOffset.UtcNow
        };
        user.PasswordHash = passwords.HashPassword(user, request.Password);
        db.Users.Add(user);

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException
            {
                SqlState: PostgresErrorCodes.UniqueViolation,
                ConstraintName: ParkingUserConfiguration.EmailIndex
            })
        {
            throw new DomainException(StatusCodes.Status409Conflict, "EMAIL_ALREADY_REGISTERED",
                "An account with this email already exists.");
        }
    }

    public async Task<LoginResponse> LoginAsync(LoginRequest request, CancellationToken ct)
    {
        var email = NormalizeEmail(request.Email);
        var user = await db.Users.SingleOrDefaultAsync(x => x.Email == email, ct);
        var result = user is null
            ? PasswordVerificationResult.Failed
            : passwords.VerifyHashedPassword(user, user.PasswordHash, request.Password);

        if (user is null || result == PasswordVerificationResult.Failed)
            throw new DomainException(StatusCodes.Status401Unauthorized, "INVALID_CREDENTIALS",
                "Email or password is incorrect.");

        if (result == PasswordVerificationResult.SuccessRehashNeeded)
        {
            user.PasswordHash = passwords.HashPassword(user, request.Password);
            await db.SaveChangesAsync(ct);
        }

        return jwt.Create(user);
    }

    private static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();
}
