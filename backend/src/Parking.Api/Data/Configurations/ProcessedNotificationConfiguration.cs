using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Parking.Api.Domain;

namespace Parking.Api.Data.Configurations;

internal sealed class ProcessedNotificationConfiguration : IEntityTypeConfiguration<ProcessedNotification>
{
    public const string TransactionIndex = "ix_processed_notifications_psp_transaction_id";

    public void Configure(EntityTypeBuilder<ProcessedNotification> notification)
    {
        notification.ToTable("processed_notifications");
        notification.Property(x => x.Status).HasMaxLength(32);
        notification.HasIndex(x => x.PspTransactionId).IsUnique().HasDatabaseName(TransactionIndex);
    }
}
