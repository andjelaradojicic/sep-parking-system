using Bank.Api.Accounts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Bank.Api.Data.Configurations;

internal sealed class BankMerchantConfiguration : IEntityTypeConfiguration<BankMerchant>
{
    public void Configure(EntityTypeBuilder<BankMerchant> merchant)
    {
        merchant.ToTable("bank_merchants");
        merchant.HasIndex(x => x.BankMerchantId).IsUnique();
        merchant.HasOne<Account>().WithOne().HasForeignKey<BankMerchant>(x => x.AccountId)
            .OnDelete(DeleteBehavior.Restrict);
        merchant.Property(x => x.BankMerchantId).HasMaxLength(64);
        merchant.Property(x => x.Name).HasMaxLength(120);
    }
}
