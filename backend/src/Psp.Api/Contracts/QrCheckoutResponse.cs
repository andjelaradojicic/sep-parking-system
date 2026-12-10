namespace Psp.Api.Contracts;

public record QrCheckoutResponse
{
    public string Payload { get; init; } = null!;
    public string QrImagePngBase64 { get; init; } = null!;
    public string RecipientName { get; init; } = null!;
    public string RecipientAccount { get; init; } = null!;
    public decimal OriginalAmount { get; init; }
    public string OriginalCurrency { get; init; } = null!;
    public decimal ExchangeRate { get; init; }
    public decimal AmountRsd { get; init; }
    public DateTimeOffset ExpiresAt { get; init; }
}
