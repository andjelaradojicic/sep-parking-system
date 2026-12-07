using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Psp.Api.Contracts;

public record AdminLoginRequest
{
    [Required]
    public string Username { get; init; } = null!;

    [Required]
    public string Password { get; init; } = null!;
}

public record MerchantLoginRequest
{
    [Required]
    public string MerchantId { get; init; } = null!;

    [Required]
    public string Password { get; init; } = null!;
}

public record ChangePasswordRequest
{
    [Required]
    public string CurrentPassword { get; init; } = null!;

    [Required, MinLength(10)]
    public string NewPassword { get; init; } = null!;
}

public record LoginResponse
{
    public string AccessToken { get; init; } = null!;
    public DateTimeOffset ExpiresAt { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? MustChangePassword { get; init; }
}
