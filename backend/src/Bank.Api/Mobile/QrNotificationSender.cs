using System.Net;

namespace Bank.Api.Mobile;

public sealed class QrNotificationSender(
    IHttpClientFactory httpFactory,
    IHostApplicationLifetime lifetime,
    ILogger<QrNotificationSender> logger)
{
    public const string HttpClientName = "psp";
    private const int MaxRetries = 5;

    public async Task SendAsync(QrPayment payment)
    {
        var notification = new
        {
            Type = "QR",
            payment.Reference,
            Status = payment.Status.ToString(),
            payment.GlobalTransactionId,
            payment.AcquirerTimestamp,
            Amount = payment.AmountRsd,
            Currency = "RSD",
        };

        if (!await TrySendAsync(notification, payment.Reference, 1, lifetime.ApplicationStopping))
            _ = RetryAsync(notification, payment.Reference, lifetime.ApplicationStopping);
    }

    private async Task RetryAsync(object notification, string reference, CancellationToken ct)
    {
        try
        {
            for (var retry = 1; retry <= MaxRetries; retry++)
            {
                await Task.Delay(TimeSpan.FromSeconds(Math.Pow(2, retry)), ct);
                if (await TrySendAsync(notification, reference, retry + 1, ct))
                    return;
            }
            logger.LogError("QR notification {Reference} was not delivered after {Attempts} attempts",
                reference, MaxRetries + 1);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
        }
    }

    private async Task<bool> TrySendAsync(object notification, string reference, int attempt, CancellationToken ct)
    {
        try
        {
            using var response = await httpFactory.CreateClient(HttpClientName)
                .PostAsJsonAsync("api/bank-notifications", notification, ct);
            if (response.IsSuccessStatusCode)
                return true;
            if ((int)response.StatusCode < 500 && response.StatusCode != HttpStatusCode.RequestTimeout)
            {
                logger.LogWarning("PSP rejected QR notification {Reference} (HTTP {StatusCode})",
                    reference, (int)response.StatusCode);
                return true;
            }
            logger.LogWarning("QR notification {Reference} attempt {Attempt} failed (HTTP {StatusCode})",
                reference, attempt, (int)response.StatusCode);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException && !ct.IsCancellationRequested)
        {
            logger.LogWarning("QR notification {Reference} attempt {Attempt} failed: {Error}", reference, attempt, ex.Message);
        }
        return false;
    }
}
