using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Parking.Api.Domain;

namespace Parking.Api.Data.Configurations;

internal sealed class ParkingUserConfiguration : IEntityTypeConfiguration<ParkingUser>
{
    public const string EmailIndex = "ix_users_email";

    public void Configure(EntityTypeBuilder<ParkingUser> user)
    {
        user.ToTable("users");
        user.Property(x => x.Email).HasMaxLength(254);
        user.HasIndex(x => x.Email).IsUnique().HasDatabaseName(EmailIndex);
    }
}
