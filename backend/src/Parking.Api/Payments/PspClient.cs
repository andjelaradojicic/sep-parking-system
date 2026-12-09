using System.Net;
using System.Text.Json;
using Sep.Shared.Errors;

namespace Parking.Api.Payments;

public sealed record PspCreateTransactionRequest(
    string MerchantOrderId, DateTimeOffset MerchantTimestamp, decimal Amount, string Currency, string Description);

public sealed record PspCreateTransactionResponse(Guid TransactionId, string Status, string CheckoutUrl);

public sealed class PspClient(HttpClient http, IConfiguration config)
{
    public async Task<PspCreateTransactionResponse> CreateAsync(PspCreateTransactionRequest order, CancellationToken ct)
    {
        var merchantId = config["Psp:MerchantId"];
        var apiKey = config["Psp:ApiKey"];
        if (!TryHttpsUrl(config["Psp:BaseUrl"], out var baseUrl) ||
            string.IsNullOrWhiteSpace(merchantId) || string.IsNullOrWhiteSpace(apiKey))
        {
            throw new DomainException(StatusCodes.Status502BadGateway, "PSP_CONFIGURATION_ERROR",
                "PSP integracija nije podešena (Psp:BaseUrl, Psp:MerchantId i Psp:ApiKey).");
        }

        using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(baseUrl!, "/api/transactions"))
        {
            Content = JsonContent.Create(order)
        };
        request.Headers.Add("X-Merchant-Id", merchantId);
        request.Headers.Add("X-Api-Key", apiKey);

        try
        {
            using var response = await http.SendAsync(request, ct);
            if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
                throw new DomainException(StatusCodes.Status502BadGateway, "PSP_AUTH_FAILED",
                    "PSP je odbio kredencijale parking trgovca.");

            if (response.StatusCode == HttpStatusCode.Conflict)
            {
                var problem = await response.Content.ReadFromJsonAsync<PspProblem>(cancellationToken: ct);
                throw problem?.Code == "METHOD_NOT_ACTIVE"
                    ? new DomainException(StatusCodes.Status409Conflict, "METHOD_NOT_ACTIVE",
                        "Parking trgovac nema aktivan način plaćanja.")
                    : new DomainException(StatusCodes.Status409Conflict, "DUPLICATE_ORDER",
                        "PSP već ima drugačiju transakciju za ovaj nalog.");
            }

            if (response.StatusCode is not (HttpStatusCode.Created or HttpStatusCode.OK))
                throw Unavailable();

            var result = await response.Content.ReadFromJsonAsync<PspCreateTransactionResponse>(cancellationToken: ct);
            if (result is null || result.TransactionId == Guid.Empty ||
                string.IsNullOrWhiteSpace(result.Status) || result.Status.Length > 32 ||
                !TryHttpsUrl(result.CheckoutUrl, out _))
                throw Unavailable();

            return result;
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException or NotSupportedException ||
            ex is OperationCanceledException && !ct.IsCancellationRequested)
        {
            throw Unavailable();
        }
    }

    private static bool TryHttpsUrl(string? value, out Uri? url) =>
        Uri.TryCreate(value, UriKind.Absolute, out url) && url.Scheme == Uri.UriSchemeHttps &&
        string.IsNullOrEmpty(url.UserInfo);

    private static DomainException Unavailable() =>
        new(StatusCodes.Status502BadGateway, "UPSTREAM_UNAVAILABLE",
            "PSP trenutno nije dostupan. Pokušaj ponovo sa istim nalogom.");

    private sealed record PspProblem(string? Code);
}
