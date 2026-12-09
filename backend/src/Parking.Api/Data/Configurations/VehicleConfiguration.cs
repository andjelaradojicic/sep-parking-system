using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Parking.Api.Domain;

namespace Parking.Api.Data.Configurations;

internal sealed class VehicleConfiguration : IEntityTypeConfiguration<Vehicle>
{
    public const string RegistrationIndex = "ix_vehicles_user_id_registration_number";

    public void Configure(EntityTypeBuilder<Vehicle> vehicle)
    {
        vehicle.ToTable("vehicles");
        vehicle.Property(x => x.RegistrationNumber).HasMaxLength(Vehicle.MaxRegistrationLength);
        vehicle.HasIndex(x => new { x.UserId, x.RegistrationNumber })
            .IsUnique()
            .HasDatabaseName(RegistrationIndex);
        vehicle.HasOne<ParkingUser>().WithMany().HasForeignKey(x => x.UserId);
    }
}
