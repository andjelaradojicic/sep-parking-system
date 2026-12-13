using Sep.Shared.Errors;

namespace Psp.Api.Payments;

public record BankExchangeRate(string Currency, decimal RateToRsd, string Source);

public record BankPaymentRequest(
    string BankMerchantId,
    decimal Amount,
    string Currency,
    string Stan,
    DateTimeOffset PspTimestamp,
    DateTimeOffset ExpiresAt,
    string ReturnUrl);

public record BankPaymentRequestResponse(Guid PaymentId, string PaymentUrl, DateTimeOffset ExpiresAt);

public record BankPaymentStatus(
    Guid PaymentId,
    string Stan,
    string Status,
    string? GlobalTransactionId,
    DateTimeOffset? AcquirerTimestamp,
    decimal Amount,
    string Currency);

public record BankQrPaymentStatus(
    string Reference,
    string Status,
    string? GlobalTransactionId,
    DateTimeOffset? AcquirerTimestamp,
    decimal AmountRsd);

public class BankClient(HttpClient http)
{
    public async Task<BankPaymentRequestResponse> CreatePaymentRequestAsync(BankPaymentRequest request,
        CancellationToken ct)
    {
        try
        {
            using var response = await http.PostAsJsonAsync("api/payment-requests", request, ct);
            if (!response.IsSuccessStatusCode)
                throw new DomainException(502, "UPSTREAM_UNAVAILABLE",
                    $"Bank rejected the payment request (HTTP {(int)response.StatusCode}).");

            return await response.Content.ReadFromJsonAsync<BankPaymentRequestResponse>(ct)
                ?? throw new DomainException(502, "UPSTREAM_UNAVAILABLE", "Bank returned an empty payment request.");
        }
        catch (HttpRequestException)
        {
            throw new DomainException(502, "UPSTREAM_UNAVAILABLE", "Bank is unavailable.");
        }
        catch (TaskCanceledException) when (!ct.IsCancellationRequested)
        {
            throw new DomainException(502, "UPSTREAM_UNAVAILABLE", "Bank did not respond in time.");
        }
    }

    public async Task<BankPaymentStatus?> GetPaymentStatusAsync(string bankMerchantId, string stan,
        DateTimeOffset pspTimestamp, CancellationToken ct)
    {
        var query = $"bankMerchantId={Uri.EscapeDataString(bankMerchantId)}&stan={stan}" +
            $"&pspTimestamp={Uri.EscapeDataString(pspTimestamp.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'"))}";
        try
        {
            using var response = await http.GetAsync($"api/payment-requests/status?{query}", ct);
            if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
                return null;
            if (!response.IsSuccessStatusCode)
                throw new DomainException(502, "UPSTREAM_UNAVAILABLE",
                    $"Bank rejected the status query (HTTP {(int)response.StatusCode}).");

            return await response.Content.ReadFromJsonAsync<BankPaymentStatus>(ct)
                ?? throw new DomainException(502, "UPSTREAM_UNAVAILABLE", "Bank returned an empty payment status.");
        }
        catch (HttpRequestException)
        {
            throw new DomainException(502, "UPSTREAM_UNAVAILABLE", "Bank is unavailable.");
        }
        catch (TaskCanceledException) when (!ct.IsCancellationRequested)
        {
            throw new DomainException(502, "UPSTREAM_UNAVAILABLE", "Bank did not respond in time.");
        }
    }

    public async Task<BankExchangeRate> GetExchangeRateAsync(string currency, CancellationToken ct)
    {
        try
        {
            return await http.GetFromJsonAsync<BankExchangeRate>($"api/exchange-rates/{currency}", ct)
                ?? throw new DomainException(502, "UPSTREAM_UNAVAILABLE", "Bank returned an empty exchange rate.");
        }
        catch (HttpRequestException)
        {
            throw new DomainException(502, "UPSTREAM_UNAVAILABLE", "Bank is unavailable.");
        }
        catch (TaskCanceledException) when (!ct.IsCancellationRequested)
        {
            throw new DomainException(502, "UPSTREAM_UNAVAILABLE", "Bank did not respond in time.");
        }
    }

    public async Task<BankQrPaymentStatus?> GetQrPaymentStatusAsync(string reference, CancellationToken ct)
    {
        try
        {
            using var response = await http.GetAsync($"api/qr-payments/{Uri.EscapeDataString(reference)}", ct);
            if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
                return null;
            if (!response.IsSuccessStatusCode)
                throw new DomainException(502, "UPSTREAM_UNAVAILABLE",
                    $"Bank rejected the QR status query (HTTP {(int)response.StatusCode}).");

            return await response.Content.ReadFromJsonAsync<BankQrPaymentStatus>(ct)
                ?? throw new DomainException(502, "UPSTREAM_UNAVAILABLE", "Bank returned an empty QR payment status.");
        }
        catch (HttpRequestException)
        {
            throw new DomainException(502, "UPSTREAM_UNAVAILABLE", "Bank is unavailable.");
        }
        catch (TaskCanceledException) when (!ct.IsCancellationRequested)
        {
            throw new DomainException(502, "UPSTREAM_UNAVAILABLE", "Bank did not respond in time.");
        }
    }
}
