using Bank.Api.Accounts;
using Bank.Api.Cards;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Bank.Api.Data.Configurations;

internal sealed class CardConfiguration : IEntityTypeConfiguration<Card>
{
    public void Configure(EntityTypeBuilder<Card> card)
    {
        card.ToTable("cards", table =>
            table.HasCheckConstraint("ck_cards_expiry_month", "expiry_month BETWEEN 1 AND 12"));
        card.HasIndex(x => x.PanHash).IsUnique();
        card.HasOne<Account>().WithMany().HasForeignKey(x => x.AccountId).OnDelete(DeleteBehavior.Restrict);
        card.Property(x => x.PanHash).HasMaxLength(64).IsFixedLength();
        card.Property(x => x.CvvHash).HasMaxLength(64).IsFixedLength();
        card.Property(x => x.PanLast4).HasMaxLength(4).IsFixedLength();
        card.Property(x => x.Scheme).HasConversion<string>().HasMaxLength(16);
        card.Property(x => x.HolderName).HasMaxLength(120);
    }
}
