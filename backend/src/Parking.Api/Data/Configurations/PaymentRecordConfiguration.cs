using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Parking.Api.Domain;

namespace Parking.Api.Data.Configurations;

internal sealed class PaymentRecordConfiguration : IEntityTypeConfiguration<PaymentRecord>
{
    public const string OrderIndex = "ix_payment_records_parking_order_id";
    public const string TransactionIndex = "ix_payment_records_psp_transaction_id";

    public void Configure(EntityTypeBuilder<PaymentRecord> payment)
    {
        payment.ToTable("payment_records");
        payment.Property(x => x.Amount).HasPrecision(18, 2);
        payment.Property(x => x.Currency).HasMaxLength(3).IsFixedLength();
        payment.Property(x => x.Status).HasMaxLength(32);
        payment.Property(x => x.PaymentMethod).HasMaxLength(32);
        payment.HasIndex(x => x.ParkingOrderId).IsUnique().HasDatabaseName(OrderIndex);
        payment.HasIndex(x => x.PspTransactionId).IsUnique().HasDatabaseName(TransactionIndex);
        payment.HasOne<ParkingOrder>().WithOne(x => x.Payment).HasForeignKey<PaymentRecord>(x => x.ParkingOrderId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
