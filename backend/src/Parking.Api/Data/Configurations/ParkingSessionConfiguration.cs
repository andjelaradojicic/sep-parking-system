using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Parking.Api.Domain;

namespace Parking.Api.Data.Configurations;

internal sealed class ParkingSessionConfiguration : IEntityTypeConfiguration<ParkingSession>
{
    public const string OrderIndex = "ix_parking_sessions_parking_order_id";

    public void Configure(EntityTypeBuilder<ParkingSession> session)
    {
        session.ToTable("parking_sessions");
        session.HasIndex(x => x.ParkingOrderId).IsUnique().HasDatabaseName(OrderIndex);
        session.HasOne<ParkingOrder>().WithOne().HasForeignKey<ParkingSession>(x => x.ParkingOrderId)
            .OnDelete(DeleteBehavior.Restrict);
        session.HasOne<ParkingUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        session.HasOne<Vehicle>().WithMany().HasForeignKey(x => x.VehicleId).OnDelete(DeleteBehavior.Restrict);
        session.HasOne<ParkingZone>().WithMany().HasForeignKey(x => x.ParkingZoneId).OnDelete(DeleteBehavior.Restrict);
    }
}
