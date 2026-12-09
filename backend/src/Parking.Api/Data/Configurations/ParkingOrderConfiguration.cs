using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Parking.Api.Domain;

namespace Parking.Api.Data.Configurations;

internal sealed class ParkingOrderConfiguration : IEntityTypeConfiguration<ParkingOrder>
{
    public const string RequestKeyIndex = "ix_parking_orders_user_id_request_key";
    public const string MerchantOrderIndex = "ix_parking_orders_merchant_order_id";
    public const string VehicleForeignKey = "fk_parking_orders_vehicles_vehicle_id";

    public void Configure(EntityTypeBuilder<ParkingOrder> order)
    {
        order.ToTable("parking_orders");
        order.Property(x => x.MerchantOrderId).HasMaxLength(64);
        order.Property(x => x.Amount).HasPrecision(18, 2);
        order.Property(x => x.Currency).HasMaxLength(3).IsFixedLength();
        order.Property(x => x.Status).HasConversion<string>().HasMaxLength(32);
        order.HasIndex(x => x.MerchantOrderId).IsUnique().HasDatabaseName(MerchantOrderIndex);
        order.HasIndex(x => new { x.UserId, x.RequestKey }).IsUnique().HasDatabaseName(RequestKeyIndex);
        order.HasOne<ParkingUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        order.HasOne<Vehicle>().WithMany().HasForeignKey(x => x.VehicleId)
            .OnDelete(DeleteBehavior.Restrict).HasConstraintName(VehicleForeignKey);
        order.HasOne<ParkingZone>().WithMany().HasForeignKey(x => x.ParkingZoneId).OnDelete(DeleteBehavior.Restrict);
    }
}
