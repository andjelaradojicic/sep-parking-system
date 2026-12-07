namespace Psp.Api.Contracts;

public record CheckoutResponse
{
    public Guid TransactionId { get; init; }
    public string MerchantName { get; init; } = null!;
    public decimal Amount { get; init; }
    public string Currency { get; init; } = null!;
    public string? Description { get; init; }
    public string Status { get; init; } = null!;
    public string? SelectedMethod { get; init; }
    public IReadOnlyList<CheckoutMethod> AvailableMethods { get; init; } = [];
    public DateTimeOffset ExpiresAt { get; init; }
}

public record CheckoutMethod(string Code, string Name);
