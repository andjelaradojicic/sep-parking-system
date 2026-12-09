using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Parking.Api.Domain;

namespace Parking.Api.Data.Configurations;

internal sealed class ParkingZoneConfiguration : IEntityTypeConfiguration<ParkingZone>
{
    public void Configure(EntityTypeBuilder<ParkingZone> zone)
    {
        zone.ToTable("parking_zones", table =>
        {
            table.HasCheckConstraint("ck_parking_zones_price", "price_per_hour > 0");
            table.HasCheckConstraint("ck_parking_zones_currency", "currency IN ('RSD', 'EUR')");
            table.HasCheckConstraint("ck_parking_zones_duration",
                """
                min_duration_minutes > 0 AND min_duration_minutes <= max_duration_minutes
                AND duration_step_minutes > 0
                AND min_duration_minutes % NULLIF(duration_step_minutes, 0) = 0
                AND max_duration_minutes % NULLIF(duration_step_minutes, 0) = 0
                """);
        });

        zone.HasKey(x => x.Id);
        zone.Property(x => x.Name).HasMaxLength(120);
        zone.Property(x => x.PricePerHour).HasPrecision(18, 2);
        zone.Property(x => x.Currency).HasMaxLength(3).IsFixedLength();

        zone.HasData(
            new ParkingZone
            {
                Id = new Guid("befbad77-f110-4d3a-8059-d1ba3381e9f5"),
                Name = "Extra zona — Centar",
                Description = "Kratkotrajno parkiranje u centru.",
                PricePerHour = 120m,
                Currency = "RSD",
                MinDurationMinutes = 30,
                MaxDurationMinutes = 120,
                DurationStepMinutes = 30,
                BillingStartTime = new TimeOnly(7, 0),
                BillingEndTime = new TimeOnly(21, 0),
                IsActive = true
            },
            new ParkingZone
            {
                Id = new Guid("3c792a11-1816-44e8-955d-f4f69ef4d9d0"),
                Name = "Crvena zona",
                Description = "Parkiranje u širem centru.",
                PricePerHour = 80m,
                Currency = "RSD",
                MinDurationMinutes = 60,
                MaxDurationMinutes = 240,
                DurationStepMinutes = 60,
                BillingStartTime = new TimeOnly(8, 0),
                BillingEndTime = new TimeOnly(20, 0),
                IsActive = true
            },
            new ParkingZone
            {
                Id = new Guid("e859e3ca-0e77-44f8-9204-ad8b60fe3d7c"),
                Name = "Extra+ zona — Garaža",
                Description = "Demo garaža sa cenom u evrima.",
                PricePerHour = 2.50m,
                Currency = "EUR",
                MinDurationMinutes = 15,
                MaxDurationMinutes = 360,
                DurationStepMinutes = 15,
                BillingStartTime = new TimeOnly(6, 0),
                BillingEndTime = new TimeOnly(23, 0),
                IsActive = true
            },
            new ParkingZone
            {
                Id = new Guid("a3c7122e-4260-4f23-b0be-42665bc4aa17"),
                Name = "Plava zona",
                Description = "Parkiranje van užeg centra.",
                PricePerHour = 60m,
                Currency = "RSD",
                MinDurationMinutes = 30,
                MaxDurationMinutes = 360,
                DurationStepMinutes = 30,
                BillingStartTime = new TimeOnly(8, 0),
                BillingEndTime = new TimeOnly(20, 0),
                IsActive = true
            });
    }
}
