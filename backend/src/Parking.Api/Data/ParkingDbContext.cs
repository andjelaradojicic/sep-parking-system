using Microsoft.EntityFrameworkCore;
using Parking.Api.Domain;

namespace Parking.Api.Data;

public class ParkingDbContext(DbContextOptions<ParkingDbContext> options) : DbContext(options)
{
    public DbSet<ParkingZone> ParkingZones => Set<ParkingZone>();
    public DbSet<ParkingUser> Users => Set<ParkingUser>();
    public DbSet<Vehicle> Vehicles => Set<Vehicle>();
    public DbSet<ParkingOrder> ParkingOrders => Set<ParkingOrder>();
    public DbSet<PaymentRecord> PaymentRecords => Set<PaymentRecord>();
    public DbSet<ParkingSession> ParkingSessions => Set<ParkingSession>();
    public DbSet<ProcessedNotification> ProcessedNotifications => Set<ProcessedNotification>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ParkingDbContext).Assembly);
    }
}
