using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Psp.Api.Domain;

namespace Psp.Api.Data.Configurations;

public class PaymentAttemptConfiguration : IEntityTypeConfiguration<PaymentAttempt>
{
    public void Configure(EntityTypeBuilder<PaymentAttempt> b)
    {
        b.ToTable("payment_attempts");
        b.HasKey(x => x.Id);

        b.Property(x => x.Stan).HasMaxLength(6).IsFixedLength();
        b.Property(x => x.PaymentUrl).HasMaxLength(500);
        b.Property(x => x.Anomaly).HasMaxLength(1000);

        b.Property(x => x.Status)
            .HasMaxLength(16)
            .HasConversion(
                v => v.ToString().ToUpperInvariant(),
                v => Enum.Parse<PaymentAttemptStatus>(v, true));

        b.HasOne(x => x.Transaction)
            .WithOne()
            .HasForeignKey<PaymentAttempt>(x => x.PspTransactionId)
            .OnDelete(DeleteBehavior.Restrict);

        b.HasIndex(x => x.PspTransactionId).IsUnique();
        b.HasIndex(x => new { x.Stan, x.PspTimestamp });
    }
}
