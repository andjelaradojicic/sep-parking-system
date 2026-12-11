using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Psp.Api.Domain;

namespace Psp.Api.Data.Configurations;

public class MerchantNotificationConfiguration : IEntityTypeConfiguration<MerchantNotification>
{
    public void Configure(EntityTypeBuilder<MerchantNotification> b)
    {
        b.ToTable("merchant_notifications");
        b.HasKey(x => x.Id);

        b.Property(x => x.Payload).HasColumnType("jsonb");
        b.Property(x => x.LastError).HasMaxLength(1000);

        b.Property(x => x.Status)
            .HasMaxLength(16)
            .HasConversion(
                v => v.ToString().ToUpperInvariant(),
                v => Enum.Parse<MerchantNotificationStatus>(v, true));

        b.HasOne(x => x.Transaction)
            .WithOne()
            .HasForeignKey<MerchantNotification>(x => x.PspTransactionId)
            .OnDelete(DeleteBehavior.Restrict);

        b.HasIndex(x => x.PspTransactionId).IsUnique();
        b.HasIndex(x => new { x.Status, x.NextAttemptAt });
    }
}
