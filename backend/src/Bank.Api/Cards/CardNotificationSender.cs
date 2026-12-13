using System.Net;
using Bank.Api.Data;
using Bank.Api.Mobile;
using Microsoft.EntityFrameworkCore;

namespace Bank.Api.Cards;

public sealed class CardNotificationSender(IServiceScopeFactory scopes, IHttpClientFactory clients,
    TimeProvider clock, IHostApplicationLifetime lifetime, ILogger<CardNotificationSender> logger)
{
    internal const int MaxAttempts = 6;
    private static readonly TimeSpan DeliveryLease = TimeSpan.FromSeconds(30);

    public async Task DeliverAsync(Guid id, bool firstAttempt = false)
    {
        var ct = lifetime.ApplicationStopping;
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<BankDbContext>();
            var now = clock.GetUtcNow();
            var leaseUntil = DateTimeOffset.FromUnixTimeMilliseconds((now + DeliveryLease).ToUnixTimeMilliseconds());
            var due = db.PaymentRequests.Where(x => x.Id == id && x.NotificationDueAt != null &&
                x.NotificationAttempts < MaxAttempts);
            due = firstAttempt ? due.Where(x => x.NotificationAttempts == 0) : due.Where(x => x.NotificationDueAt <= now);
            var claimed = await due.ExecuteUpdateAsync(set => set
                .SetProperty(x => x.NotificationAttempts, x => x.NotificationAttempts + 1)
                .SetProperty(x => x.NotificationDueAt, (DateTimeOffset?)leaseUntil), ct);
            if (claimed == 0) return;

            var payment = await db.PaymentRequests.AsNoTracking()
                .SingleOrDefaultAsync(x => x.Id == id && x.NotificationDueAt == leaseUntil, ct);
            if (payment is null) return;
            var retry = await SendAsync(payment, ct);
            if (retry && payment.NotificationAttempts == MaxAttempts)
                logger.LogError("Card notification for {PaymentId} exhausted its retries.", payment.PaymentId);

            DateTimeOffset? next = retry && payment.NotificationAttempts < MaxAttempts
                ? clock.GetUtcNow().AddSeconds(1 << payment.NotificationAttempts)
                : null;
            await db.PaymentRequests.Where(x => x.Id == id && x.NotificationAttempts == payment.NotificationAttempts &&
                    x.NotificationDueAt == leaseUntil)
                .ExecuteUpdateAsync(set => set.SetProperty(x => x.NotificationDueAt, next), ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { }
        catch (Exception ex)
        {
            logger.LogError(ex, "Card notification retry state could not be updated for {RequestId}.", id);
        }
    }

    private async Task<bool> SendAsync(PaymentRequest payment, CancellationToken ct)
    {
        var message = new
        {
            Type = "CARD",
            payment.Stan,
            payment.PspTimestamp,
            payment.PaymentId,
            Status = payment.Status.ToString(),
            payment.GlobalTransactionId,
            payment.AcquirerTimestamp,
            payment.Amount,
            payment.Currency
        };
        try
        {
            using var response = await clients.CreateClient(QrNotificationSender.HttpClientName)
                .PostAsJsonAsync("api/bank-notifications", message, ct);
            if (response.IsSuccessStatusCode) return false;
            logger.LogWarning("PSP returned {Status} for card notification {PaymentId}.", response.StatusCode, payment.PaymentId);
            return (int)response.StatusCode >= 500 ||
                response.StatusCode is HttpStatusCode.RequestTimeout or HttpStatusCode.TooManyRequests;
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException && !ct.IsCancellationRequested)
        {
            logger.LogWarning("Temporary delivery failure for card notification {PaymentId}.", payment.PaymentId);
            return true;
        }
    }
}
