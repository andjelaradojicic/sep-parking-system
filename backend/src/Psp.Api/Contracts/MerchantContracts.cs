using System.ComponentModel.DataAnnotations;

namespace Psp.Api.Contracts;

public record MerchantProfileResponse
{
    public string MerchantId { get; init; } = null!;
    public string Name { get; init; } = null!;
    public string Email { get; init; } = null!;
    public string SuccessUrl { get; init; } = null!;
    public string FailedUrl { get; init; } = null!;
    public string ErrorUrl { get; init; } = null!;
    public string? NotificationUrl { get; init; }
}

public record UpdateMerchantUrlsRequest
{
    [Required, MaxLength(500)]
    public string SuccessUrl { get; init; } = null!;

    [Required, MaxLength(500)]
    public string FailedUrl { get; init; } = null!;

    [Required, MaxLength(500)]
    public string ErrorUrl { get; init; } = null!;

    [MaxLength(500)]
    public string? NotificationUrl { get; init; }
}

public record SetPaymentMethodActiveRequest
{
    [Required]
    public bool? IsActive { get; init; }
}
