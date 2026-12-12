using Bank.Api.Accounts;
using Bank.Api.Mobile;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Bank.Api.Data.Configurations;

internal sealed class QrPaymentConfiguration : IEntityTypeConfiguration<QrPayment>
{
    public const string ReferenceIndex = "ix_qr_payments_reference";

    public void Configure(EntityTypeBuilder<QrPayment> payment)
    {
        payment.ToTable("qr_payments", table =>
            table.HasCheckConstraint("ck_qr_payments_amount", "amount_rsd > 0"));
        payment.HasIndex(x => x.Reference).IsUnique().HasDatabaseName(ReferenceIndex);
        payment.HasIndex(x => x.GlobalTransactionId).IsUnique();
        payment.HasOne<Account>().WithMany().HasForeignKey(x => x.PayerAccountId)
            .OnDelete(DeleteBehavior.Restrict);
        payment.Property(x => x.Reference).HasMaxLength(24);
        payment.Property(x => x.RecipientAccountNumber).HasMaxLength(18).IsFixedLength();
        payment.Property(x => x.AmountRsd).HasPrecision(18, 2);
        payment.Property(x => x.Status).HasConversion<string>().HasMaxLength(16);
        payment.Property(x => x.GlobalTransactionId).HasMaxLength(64);
    }
}
