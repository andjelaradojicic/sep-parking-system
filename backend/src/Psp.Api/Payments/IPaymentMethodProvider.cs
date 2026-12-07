using Psp.Api.Domain;

namespace Psp.Api.Payments;

public interface IPaymentMethodProvider
{
    string Code { get; }
    Task<StartPaymentResult> StartAsync(PspTransaction transaction, CancellationToken ct);
    Task<ProviderStatus> QueryStatusAsync(PspTransaction transaction, CancellationToken ct);
}

public record StartPaymentResult
{
    public string? PaymentUrl { get; init; }
    public string? QrPayload { get; init; }
    public string? QrImageBase64 { get; init; }
}

public enum ProviderStatus
{
    Pending,
    Approved,
    Declined,
    Error,
    NotFound,
}
