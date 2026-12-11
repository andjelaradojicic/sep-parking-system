using Bank.Api.Accounts;
using Bank.Api.Cards;
using Microsoft.EntityFrameworkCore;

namespace Bank.Api.Data;

internal static class BankDemoSeeder
{
    private const long SeedLock = 1975202607;
    private const int DemoBankCode = 999;
    private static readonly Guid SellerId = new("e54346ec-8e15-46c6-8474-f8ef1bacc171");
    private static readonly Guid Buyer1Id = new("6c24373d-a120-48bd-8488-098ee24cc141");
    private static readonly Guid Buyer2Id = new("cdde265a-12b7-4594-85cd-ff3373b99072");
    private static readonly Guid Buyer3Id = new("e78dc4f5-3e3b-4294-951a-f273982b6d8d");
    private static readonly Guid MerchantId = new("23535585-6c47-400d-881f-2ef6682025db");

    public static async Task SeedAsync(BankDbContext db, CardHasher hasher, CancellationToken ct = default)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock({SeedLock})", ct);

        var accounts = new[]
        {
            CreateAccount(SellerId, 1, "Parking Novi Sad", 0m),
            CreateAccount(Buyer1Id, 2, "Demo Kupac Jedan", 25_000m),
            CreateAccount(Buyer2Id, 3, "Demo Kupac Dva", 15_000m),
            CreateAccount(Buyer3Id, 4, "Demo Kupac Tri", 5m)
        };
        var accountIds = accounts.Select(x => x.Id).ToArray();
        var existingAccounts = await db.Accounts.Where(x => accountIds.Contains(x.Id)).Select(x => x.Id).ToListAsync(ct);
        db.Accounts.AddRange(accounts.Where(x => !existingAccounts.Contains(x.Id)));

        if (!await db.BankMerchants.AnyAsync(x => x.Id == MerchantId, ct))
        {
            db.BankMerchants.Add(new BankMerchant
            {
                Id = MerchantId, BankMerchantId = "ACQ-MRC-0001", AccountId = SellerId, Name = "Parking Novi Sad"
            });
        }

        var cards = new[]
        {
            CreateCard("9aff8fd1-b609-41df-827e-5b0809509d89", accounts[1], CardScheme.VISA, "4111111111111111", "123", hasher),
            CreateCard("36e42ce4-047b-44d2-95a0-d09f6959b912", accounts[2], CardScheme.MASTERCARD, "5555555555554444", "234", hasher),
            CreateCard("ea4a8834-5007-42ba-be19-e918438db852", accounts[2], CardScheme.DINACARD, "9891000000000003", "345", hasher),
            CreateCard("e973cf76-ba73-4747-a0c1-89fbcfa51580", accounts[3], CardScheme.VISA, "4000000000000002", "456", hasher)
        };
        var cardIds = cards.Select(x => x.Id).ToArray();
        var existingCards = await db.Cards.Where(x => cardIds.Contains(x.Id)).Select(x => x.Id).ToListAsync(ct);
        db.Cards.AddRange(cards.Where(x => !existingCards.Contains(x.Id)));

        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
    }

    private static Account CreateAccount(Guid id, long sequence, string owner, decimal balance) => new()
    {
        Id = id,
        AccountNumber = AccountNumber.Generate(DemoBankCode, sequence),
        OwnerName = owner,
        Balance = balance
    };

    // These are synthetic fixtures for the local simulated bank, not live card credentials.
    private static Card CreateCard(string id, Account account, CardScheme scheme, string pan, string cvv, CardHasher hasher) =>
        new()
        {
            Id = Guid.Parse(id),
            AccountId = account.Id,
            Scheme = scheme,
            PanHash = hasher.HashPan(pan),
            PanLast4 = pan[^4..],
            CvvHash = hasher.HashCvv(pan, cvv),
            ExpiryMonth = 12,
            ExpiryYear = 2035,
            HolderName = account.OwnerName
        };
}
