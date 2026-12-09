namespace Parking.Api.Domain;

public sealed class ParkingUser
{
    public Guid Id { get; init; }
    public required string Email { get; init; }
    public string PasswordHash { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; init; }
}
