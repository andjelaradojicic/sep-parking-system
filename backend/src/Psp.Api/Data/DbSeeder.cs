using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Psp.Api.Domain;

namespace Psp.Api.Data;

public static class DbSeeder
{
    private const string ParkingMerchantId = "MRC-PARKING-01";
    private const string ParkingBankAccount = "845000000040484987";
    private const string ParkingRecipientName = "Parking Novi Sad";
    private const string SuperAdminUsername = "admin";

    public static async Task SeedAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PspDbContext>();
        var config = scope.ServiceProvider.GetRequiredService<IConfiguration>();

        await SeedSuperAdminAsync(db, config);
        await SeedParkingMerchantAsync(db, config);
        await db.SaveChangesAsync();
    }

    private static async Task SeedSuperAdminAsync(PspDbContext db, IConfiguration config)
    {
        if (await db.Admins.AnyAsync(a => a.Username == SuperAdminUsername))
            return;

        var admin = new Admin { Username = SuperAdminUsername, PasswordHash = "" };
        admin.PasswordHash = new PasswordHasher<Admin>().HashPassword(admin, Required(config, "Seed:SuperAdminPassword"));
        db.Admins.Add(admin);
    }

    private static async Task SeedParkingMerchantAsync(PspDbContext db, IConfiguration config)
    {
        var existing = await db.Merchants.FirstOrDefaultAsync(m => m.MerchantId == ParkingMerchantId);
        if (existing is not null)
        {
            // Merchants created before passwords existed have an empty hash; give them the seed password once.
            if (existing.PasswordHash.Length == 0)
            {
                existing.PasswordHash = new PasswordHasher<Merchant>().HashPassword(existing, Required(config, "Seed:ParkingPassword"));
                existing.MustChangePassword = true;
            }
            // Merchants created before QR support have no recipient data; fill it once.
            existing.BankAccountNumber ??= ParkingBankAccount;
            existing.RecipientName ??= ParkingRecipientName;
            return;
        }

        var apiKey = Required(config, "Seed:ParkingApiKey");
        var merchant = new Merchant
        {
            MerchantId = ParkingMerchantId,
            Name = "Parking Novi Sad",
            Email = "parking@sep.rs",
            ApiKeyHash = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(apiKey))),
            PasswordHash = "",
            MustChangePassword = true,
            SuccessUrl = "https://localhost:4201/payment/success",
            FailedUrl = "https://localhost:4201/payment/failed",
            ErrorUrl = "https://localhost:4201/payment/error",
            BankAccountNumber = ParkingBankAccount,
            RecipientName = ParkingRecipientName,
            IsActive = true,
            CreatedAt = DateTimeOffset.UtcNow,
        };
        merchant.PasswordHash = new PasswordHasher<Merchant>().HashPassword(merchant, Required(config, "Seed:ParkingPassword"));
        merchant.PaymentMethods.Add(new MerchantPaymentMethod { PaymentMethodId = 1, IsActive = true });
        merchant.PaymentMethods.Add(new MerchantPaymentMethod { PaymentMethodId = 2, IsActive = true });

        db.Merchants.Add(merchant);
    }

    private static string Required(IConfiguration config, string key) =>
        config[key] ?? throw new InvalidOperationException($"{key} not found in the .env file of Psp.Api.");
}
