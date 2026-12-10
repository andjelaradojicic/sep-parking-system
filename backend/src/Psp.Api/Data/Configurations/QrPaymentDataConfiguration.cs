using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Psp.Api.Domain;

namespace Psp.Api.Data.Configurations;

public class QrPaymentDataConfiguration : IEntityTypeConfiguration<QrPaymentData>
{
    public void Configure(EntityTypeBuilder<QrPaymentData> b)
    {
        b.ToTable("qr_payment_data");
        b.HasKey(x => x.Id);

        b.Property(x => x.QrPayload).HasMaxLength(500);
        b.Property(x => x.Reference).HasMaxLength(24);
        b.Property(x => x.OriginalAmount).HasPrecision(18, 2);
        b.Property(x => x.OriginalCurrency).HasMaxLength(3).IsFixedLength();
        b.Property(x => x.ExchangeRate).HasPrecision(18, 6);
        b.Property(x => x.ExchangeRateSource).HasMaxLength(32);
        b.Property(x => x.AmountRsd).HasPrecision(18, 2);

        b.HasOne(x => x.Transaction)
            .WithOne()
            .HasForeignKey<QrPaymentData>(x => x.PspTransactionId)
            .OnDelete(DeleteBehavior.Restrict);

        b.HasIndex(x => x.PspTransactionId).IsUnique();
        b.HasIndex(x => x.Reference).IsUnique();
    }
}
