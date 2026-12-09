using Microsoft.EntityFrameworkCore;
using Npgsql;
using Parking.Api.Contracts;
using Parking.Api.Data;
using Parking.Api.Data.Configurations;
using Parking.Api.Domain;
using Sep.Shared.Errors;

namespace Parking.Api.Services;

public sealed class VehicleService(ParkingDbContext db)
{
    public Task<List<VehicleResponse>> ListAsync(Guid userId, CancellationToken ct) =>
        db.Vehicles
            .Where(x => x.UserId == userId)
            .OrderBy(x => x.RegistrationNumber)
            .Select(x => new VehicleResponse(x.Id, x.RegistrationNumber))
            .ToListAsync(ct);

    public async Task<VehicleResponse> AddAsync(Guid userId, AddVehicleRequest request, CancellationToken ct)
    {
        var number = string.Concat(request.RegistrationNumber.Where(c => !char.IsWhiteSpace(c)))
            .Normalize().ToUpperInvariant();
        if (number.Length > Vehicle.MaxRegistrationLength ||
            !number.Any(char.IsLetterOrDigit) ||
            number.Any(c => !char.IsLetterOrDigit(c) && c != '-'))
        {
            throw new DomainException(StatusCodes.Status400BadRequest, "VALIDATION_FAILED",
                "Registration number must contain 1–20 letters, digits or hyphens.",
                new Dictionary<string, string[]>
                {
                    ["registrationNumber"] = ["Use letters, digits or hyphens, with at least one letter or digit."]
                });
        }

        var vehicle = new Vehicle
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            RegistrationNumber = number,
            CreatedAt = DateTimeOffset.UtcNow
        };
        db.Vehicles.Add(vehicle);

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            ConstraintName: VehicleConfiguration.RegistrationIndex
        })
        {
            throw new DomainException(StatusCodes.Status409Conflict, "VEHICLE_ALREADY_REGISTERED",
                "A vehicle with this registration number already exists for this user.");
        }

        return new VehicleResponse(vehicle.Id, vehicle.RegistrationNumber);
    }

    public async Task DeleteAsync(Guid userId, Guid id, CancellationToken ct)
    {
        int deleted;
        try
        {
            deleted = await db.Vehicles.Where(x => x.UserId == userId && x.Id == id).ExecuteDeleteAsync(ct);
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.ForeignKeyViolation &&
            ex.ConstraintName == ParkingOrderConfiguration.VehicleForeignKey)
        {
            throw new DomainException(StatusCodes.Status409Conflict, "VEHICLE_HAS_ORDERS",
                "Vozilo koje je vezano za parking nalog ne može se obrisati.");
        }

        if (deleted == 0)
            throw new DomainException(StatusCodes.Status404NotFound, "VEHICLE_NOT_FOUND", "Vehicle not found.");
    }
}
