using Bank.Api.Accounts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Bank.Api.Data.Configurations;

internal sealed class AccountConfiguration : IEntityTypeConfiguration<Account>
{
    public void Configure(EntityTypeBuilder<Account> account)
    {
        account.ToTable("accounts", table =>
        {
            table.HasCheckConstraint("ck_accounts_available_balance",
                "reserved_amount >= 0 AND balance >= reserved_amount");
            table.HasCheckConstraint("ck_accounts_currency", "currency = 'RSD'");
            table.HasCheckConstraint("ck_accounts_number",
                "CASE WHEN account_number ~ '^[0-9]{18}$' THEN mod(account_number::numeric, 97) = 1 ELSE false END");
        });
        account.HasIndex(x => x.AccountNumber).IsUnique();
        account.Property(x => x.AccountNumber).HasMaxLength(18).IsFixedLength();
        account.Property(x => x.OwnerName).HasMaxLength(120);
        account.Property(x => x.Currency).HasMaxLength(3).IsFixedLength();
        account.Property(x => x.Balance).HasPrecision(18, 2);
        account.Property(x => x.ReservedAmount).HasPrecision(18, 2);
        account.Property(x => x.RowVersion).HasColumnName("xmin").IsRowVersion();
    }
}
