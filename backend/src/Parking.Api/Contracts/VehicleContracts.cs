using System.ComponentModel.DataAnnotations;

namespace Parking.Api.Contracts;

public sealed record AddVehicleRequest([Required, StringLength(100)] string RegistrationNumber);

public sealed record VehicleResponse(Guid Id, string RegistrationNumber);
