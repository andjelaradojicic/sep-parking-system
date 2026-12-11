using Microsoft.EntityFrameworkCore;
using Psp.Api.Data;
using Psp.Api.Domain;
using Psp.Api.Notifications;
using Psp.Api.Payments;

namespace Psp.Api.Services;

public class TransactionExpiryJob(IServiceScopeFactory scopes, ILogger<TransactionExpiryJob> logger)
    : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(30);
    private const int BatchSize = 50;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval);
        do
        {
            try
            {
                await ExpireDueAsync(stoppingToken);
            }
            catch (Exception e) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogError(e, "Transaction expiry run failed");
            }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task ExpireDueAsync(CancellationToken ct)
    {
        List<Guid> due;
        using (var scope = scopes.CreateScope())
        {
            var now = DateTimeOffset.UtcNow;
            due = await scope.ServiceProvider.GetRequiredService<PspDbContext>().Transactions
                .Where(t => (t.Status == PspTransactionStatus.Created || t.Status == PspTransactionStatus.Pending)
                    && t.ExpiresAt < now)
                .OrderBy(t => t.ExpiresAt)
                .Select(t => t.Id)
                .Take(BatchSize)
                .ToListAsync(ct);
        }

        foreach (var id in due)
        {
            try
            {
                await ExpireAsync(id, ct);
            }
            catch (Exception e) when (!ct.IsCancellationRequested)
            {
                logger.LogWarning(e, "Could not expire transaction {TransactionId}", id);
            }
        }
    }

    private async Task ExpireAsync(Guid id, CancellationToken ct)
    {
        using var scope = scopes.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PspDbContext>();
        var transaction = await db.Transactions.FirstAsync(t => t.Id == id, ct);
        if (transaction.IsFinal)
            return;

        var status = PspTransactionStatus.Expired;
        if (transaction.Status == PspTransactionStatus.Pending && transaction.PaymentMethod is not null)
        {
            var providers = scope.ServiceProvider.GetRequiredService<PaymentMethodProviderRegistry>();
            status = await providers.Get(transaction.PaymentMethod).QueryStatusAsync(transaction, ct) switch
            {
                ProviderStatus.Approved => PspTransactionStatus.Succeeded,
                ProviderStatus.Declined => PspTransactionStatus.Failed,
                ProviderStatus.Error => PspTransactionStatus.Error,
                _ => PspTransactionStatus.Expired,
            };
        }

        scope.ServiceProvider.GetRequiredService<TransactionCompletion>()
            .Complete(transaction, status, DateTimeOffset.UtcNow);
        try
        {
            await db.SaveChangesAsync(ct);
            logger.LogInformation("Transaction {TransactionId} completed as {Status} after expiry", id, status);
        }
        catch (DbUpdateException)
        {
            logger.LogInformation("Transaction {TransactionId} was completed concurrently", id);
        }
    }
}
