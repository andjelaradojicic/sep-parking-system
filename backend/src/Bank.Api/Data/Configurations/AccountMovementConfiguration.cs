using Bank.Api.Accounts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Bank.Api.Data.Configurations;

internal sealed class AccountMovementConfiguration : IEntityTypeConfiguration<AccountMovement>
{
    public void Configure(EntityTypeBuilder<AccountMovement> movement)
    {
        movement.ToTable("account_movements", t => t.HasCheckConstraint("ck_account_movements_amount",
            "(type IN ('RESERVATION', 'DEBIT') AND amount < 0) OR (type = 'CREDIT' AND amount > 0)"));
        movement.HasOne<Account>().WithMany().HasForeignKey(x => x.AccountId).OnDelete(DeleteBehavior.Restrict);
        movement.Property(x => x.Amount).HasPrecision(18, 2);
        movement.Property(x => x.Type).HasConversion<string>().HasMaxLength(16);
        movement.HasIndex(x => new { x.GlobalTransactionId, x.AccountId, x.Type }).IsUnique();
    }
}
