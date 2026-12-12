using Bank.Api.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Bank.Api.Mobile;

internal static class MobileDemoSeeder
{
    private static readonly (Guid Id, string Username, string FullName, Guid AccountId)[] Customers =
    [
        (new("0b7c64a3-5a3e-4c55-9d1e-6f0a0c3c1a01"), "kupac1", "Demo Kupac Jedan", new("6c24373d-a120-48bd-8488-098ee24cc141")),
        (new("0b7c64a3-5a3e-4c55-9d1e-6f0a0c3c1a02"), "kupac2", "Demo Kupac Dva", new("cdde265a-12b7-4594-85cd-ff3373b99072")),
        (new("0b7c64a3-5a3e-4c55-9d1e-6f0a0c3c1a03"), "kupac3", "Demo Kupac Tri", new("e78dc4f5-3e3b-4294-951a-f273982b6d8d")),
    ];

    public static async Task SeedAsync(BankDbContext db, IPasswordHasher<BankCustomer> hasher, IConfiguration config,
        CancellationToken ct = default)
    {
        var password = config["Seed:MobilePassword"]
            ?? throw new InvalidOperationException("Seed:MobilePassword not found in the .env file of Bank.Api.");

        var ids = Customers.Select(x => x.Id).ToArray();
        var existing = await db.BankCustomers.Where(x => ids.Contains(x.Id)).Select(x => x.Id).ToListAsync(ct);
        foreach (var c in Customers.Where(c => !existing.Contains(c.Id)))
        {
            var customer = new BankCustomer { Id = c.Id, Username = c.Username, FullName = c.FullName, PasswordHash = "" };
            customer.PasswordHash = hasher.HashPassword(customer, password);
            db.BankCustomers.Add(customer);
        }
        await db.SaveChangesAsync(ct);

        foreach (var c in Customers)
        {
            var account = await db.Accounts.SingleAsync(x => x.Id == c.AccountId, ct);
            account.OwnerCustomerId ??= c.Id;
        }
        await db.SaveChangesAsync(ct);
    }
}
