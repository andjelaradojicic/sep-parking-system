namespace Parking.Api.Domain;

public sealed class Vehicle
{
    public Guid Id { get; init; }
    public Guid UserId { get; init; }
    public required string RegistrationNumber { get; init; }
    public DateTimeOffset CreatedAt { get; init; }

    public const int MaxRegistrationLength = 20;
}
