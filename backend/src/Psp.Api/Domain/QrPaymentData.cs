namespace Psp.Api.Domain;

public class QrPaymentData
{
    public Guid Id { get; set; }
    public Guid PspTransactionId { get; set; }
    public PspTransaction Transaction { get; set; } = null!;

    public required string QrPayload { get; set; }
    public required string Reference { get; set; }

    public decimal OriginalAmount { get; set; }
    public required string OriginalCurrency { get; set; }
    public decimal ExchangeRate { get; set; }
    public required string ExchangeRateSource { get; set; }
    public decimal AmountRsd { get; set; }

    public DateTimeOffset ExpiresAt { get; set; }
}
