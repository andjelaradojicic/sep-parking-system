using System.ComponentModel.DataAnnotations;

namespace Psp.Api.Contracts;

public record PaymentMethodResponse(string Code, string Name, bool IsAvailable);

public record MerchantPaymentMethodResponse(string Code, string Name, bool IsActive);

public record MerchantSummaryResponse
{
    public string MerchantId { get; init; } = null!;
    public string Name { get; init; } = null!;
    public string Email { get; init; } = null!;
    public bool IsActive { get; init; }
    public bool MustChangePassword { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public List<MerchantPaymentMethodResponse> PaymentMethods { get; init; } = [];
}

public record CreateMerchantRequest
{
    [Required, MaxLength(200)]
    public string Name { get; init; } = null!;

    [Required, EmailAddress, MaxLength(254)]
    public string Email { get; init; } = null!;

    [Required, MinLength(1)]
    public string[] PaymentMethodCodes { get; init; } = null!;
}

public record CreateMerchantResponse(string MerchantId, string InitialPassword, string ApiKey, string NotificationSecret);

public record UpdateSubscriptionRequest
{
    [Required, MinLength(1)]
    public string[] Codes { get; init; } = null!;
}
