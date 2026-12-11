using Sep.Shared.Errors;

namespace Psp.Api.Payments;

public record BankExchangeRate(string Currency, decimal RateToRsd, string Source);

public class BankClient(HttpClient http)
{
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
}
