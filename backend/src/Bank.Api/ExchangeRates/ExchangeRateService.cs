using System.Text.Json.Serialization;
using Microsoft.Extensions.Caching.Memory;
using Sep.Shared.Errors;

namespace Bank.Api.ExchangeRates;

public record ExchangeRateResponse(string Currency, decimal RateToRsd, string Source, DateOnly Date);

public class ExchangeRateService(
    HttpClient http,
    IMemoryCache cache,
    IConfiguration config,
    ILogger<ExchangeRateService> logger)
{
    private const string ExternalSource = "kurs.resenje.org";
    private const string FallbackSource = "FALLBACK";
    private static readonly string[] SupportedCurrencies = ["RSD", "EUR"];

    public async Task<ExchangeRateResponse> GetRateToRsdAsync(string currency, CancellationToken ct)
    {
        currency = currency.ToUpperInvariant();
        if (!SupportedCurrencies.Contains(currency))
            throw new DomainException(400, "VALIDATION_FAILED", $"Currency '{currency}' is not supported.");

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        if (currency == "RSD")
            return new ExchangeRateResponse(currency, 1m, "NONE", today);

        var cacheKey = $"rate:{currency}";
        if (cache.TryGetValue(cacheKey, out ExchangeRateResponse? cached))
            return cached!;

        try
        {
            var rate = await http.GetFromJsonAsync<KursResponse>(
                $"api/v1/currencies/{currency.ToLowerInvariant()}/rates/today", ct);
            if (rate is null || rate.ExchangeMiddle <= 0)
                throw new InvalidOperationException("Exchange rate response has no middle rate.");

            var result = new ExchangeRateResponse(currency, rate.ExchangeMiddle, ExternalSource, rate.Date);
            cache.Set(cacheKey, result, TimeSpan.FromMinutes(config.GetValue("ExchangeRates:CacheMinutes", 10)));
            return result;
        }
        catch (Exception e) when (
            e is HttpRequestException or TaskCanceledException or InvalidOperationException or System.Text.Json.JsonException
            && !ct.IsCancellationRequested)
        {
            var fallback = config.GetValue<decimal?>($"Bank:FallbackRates:{currency}");
            if (fallback is null)
                throw new DomainException(502, "UPSTREAM_UNAVAILABLE", "Exchange rate service is unavailable.");

            logger.LogWarning(e, "Exchange rate service unavailable, using fallback rate {Rate} for {Currency}", fallback, currency);
            return new ExchangeRateResponse(currency, fallback.Value, FallbackSource, today);
        }
    }

    private record KursResponse(
        [property: JsonPropertyName("exchange_middle")] decimal ExchangeMiddle,
        [property: JsonPropertyName("date")] DateOnly Date);
}
