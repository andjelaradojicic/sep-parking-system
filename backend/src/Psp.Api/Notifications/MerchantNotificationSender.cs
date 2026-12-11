using System.Net;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Psp.Api.Data;
using Psp.Api.Domain;

namespace Psp.Api.Notifications;

public class MerchantNotificationSender(
    IServiceScopeFactory scopes,
    IHttpClientFactory httpClients,
    NotificationSecretProtector secrets,
    ILogger<MerchantNotificationSender> logger) : BackgroundService
{
    public const string HttpClientName = "merchant-notifications";
    public static readonly HttpRequestOptionsKey<string> SecretOption = new("NotificationSecret");

    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan FirstRetryDelay = TimeSpan.FromSeconds(10);
    private const int MaxAttempts = 10;
    private const int BatchSize = 20;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval);
        do
        {
            try
            {
                await SendDueAsync(stoppingToken);
            }
            catch (Exception e) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogError(e, "Merchant notification run failed");
            }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task SendDueAsync(CancellationToken ct)
    {
        using var scope = scopes.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PspDbContext>();
        var now = DateTimeOffset.UtcNow;

        var due = await db.MerchantNotifications
            .Include(n => n.Transaction).ThenInclude(t => t.Merchant)
            .Where(n => n.Status == MerchantNotificationStatus.Pending && n.NextAttemptAt <= now)
            .OrderBy(n => n.NextAttemptAt)
            .Take(BatchSize)
            .ToListAsync(ct);

        foreach (var notification in due)
        {
            await SendAsync(notification, ct);
            await db.SaveChangesAsync(ct);
        }
    }

    private async Task SendAsync(MerchantNotification notification, CancellationToken ct)
    {
        var merchant = notification.Transaction.Merchant;
        if (merchant.NotificationUrl is null || merchant.NotificationSecretEncrypted is null)
        {
            Stop(notification, "Merchant has no notification URL or secret.");
            return;
        }

        string secret;
        try
        {
            secret = secrets.Unprotect(merchant.NotificationSecretEncrypted);
        }
        catch (CryptographicException)
        {
            Stop(notification, "Merchant notification secret cannot be decrypted.");
            return;
        }

        notification.Attempts++;
        using var request = new HttpRequestMessage(HttpMethod.Post, merchant.NotificationUrl)
        {
            Content = new StringContent(notification.Payload, Encoding.UTF8, "application/json"),
        };
        request.Options.Set(SecretOption, secret);

        try
        {
            using var response = await httpClients.CreateClient(HttpClientName).SendAsync(request, ct);
            if (response.IsSuccessStatusCode)
            {
                notification.Status = MerchantNotificationStatus.Delivered;
                notification.DeliveredAt = DateTimeOffset.UtcNow;
                notification.LastError = null;
                logger.LogInformation("Notification for transaction {TransactionId} delivered",
                    notification.PspTransactionId);
                return;
            }

            var error = $"HTTP {(int)response.StatusCode}: {Truncate(await response.Content.ReadAsStringAsync(ct))}";
            if (response.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.NotFound)
                Stop(notification, error);
            else
                Retry(notification, error);
        }
        catch (Exception e) when (e is HttpRequestException || e is TaskCanceledException && !ct.IsCancellationRequested)
        {
            Retry(notification, e.Message);
        }
    }

    private void Retry(MerchantNotification notification, string error)
    {
        notification.LastError = Truncate(error);
        if (notification.Attempts >= MaxAttempts)
        {
            Stop(notification, $"Gave up after {MaxAttempts} attempts. Last error: {error}");
            return;
        }

        notification.NextAttemptAt = DateTimeOffset.UtcNow + FirstRetryDelay * Math.Pow(2, notification.Attempts - 1);
        logger.LogWarning("Notification for transaction {TransactionId} failed (attempt {Attempt}): {Error}",
            notification.PspTransactionId, notification.Attempts, error);
    }

    private void Stop(MerchantNotification notification, string error)
    {
        notification.Status = MerchantNotificationStatus.Failed;
        notification.LastError = Truncate(error);
        logger.LogError("Notification for transaction {TransactionId} not delivered: {Error}",
            notification.PspTransactionId, error);
    }

    private static string Truncate(string text) => text.Length <= 1000 ? text : text[..1000];
}
