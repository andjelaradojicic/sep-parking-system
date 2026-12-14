using Bank.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace Bank.Api.Cards;

public sealed class CardPaymentExpiryWorker(IServiceScopeFactory scopes, CardNotificationSender notifications,
    TimeProvider clock, ILogger<CardPaymentExpiryWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(2), clock);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var db = scope.ServiceProvider.GetRequiredService<BankDbContext>();
                var now = clock.GetUtcNow();
                await db.PaymentRequests
                    .Where(x => x.Status == PaymentRequestStatus.CREATED && !x.AttemptUsed && x.ExpiresAt <= now)
                    .ExecuteUpdateAsync(set => set
                        .SetProperty(x => x.Status, PaymentRequestStatus.EXPIRED)
                        .SetProperty(x => x.NotificationDueAt, (DateTimeOffset?)now), stoppingToken);

                // A process can stop after claiming its last allowed delivery.
                var exhausted = await db.PaymentRequests
                    .Where(x => x.NotificationDueAt <= now && x.NotificationAttempts >= CardNotificationSender.MaxAttempts)
                    .ExecuteUpdateAsync(set => set.SetProperty(x => x.NotificationDueAt, (DateTimeOffset?)null), stoppingToken);
                if (exhausted > 0)
                    logger.LogWarning("Cleared expired final delivery leases for {Count} card notifications.", exhausted);
                var ids = await db.PaymentRequests.Where(x => x.NotificationDueAt <= now &&
                        x.NotificationAttempts < CardNotificationSender.MaxAttempts)
                    .OrderBy(x => x.NotificationDueAt).Take(8).Select(x => x.Id).ToListAsync(stoppingToken);
                await Task.WhenAll(ids.Select(id => notifications.DeliverAsync(id)));
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { return; }
            catch (Exception ex)
            {
                logger.LogError(ex, "Card payment maintenance failed.");
            }
        }
    }
}
