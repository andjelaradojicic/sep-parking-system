using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using Psp.Api.Data;
using Psp.Api.Domain;
using Sep.Shared.Errors;

namespace Psp.Api.Payments;

public class CardProvider(PspDbContext db, BankClient bank, IConfiguration config) : IPaymentMethodProvider
{
    public const string MethodCode = "CARD";

    public string Code => MethodCode;

    public async Task<StartPaymentResult> StartAsync(PspTransaction transaction, CancellationToken ct)
    {
        var bankMerchantId = transaction.Merchant.BankMerchantId
            ?? throw new DomainException(409, "METHOD_NOT_ACTIVE", "Merchant has no acquirer bank account for cards.");

        var pspTimestamp = DateTimeOffset.FromUnixTimeSeconds(DateTimeOffset.UtcNow.ToUnixTimeSeconds());
        var stan = await NewStanAsync(pspTimestamp, ct);

        var response = await bank.CreatePaymentRequestAsync(new BankPaymentRequest(
            bankMerchantId,
            transaction.Amount,
            transaction.Currency,
            stan,
            pspTimestamp,
            transaction.ExpiresAt,
            $"{config["Checkout:BaseUrl"]}/checkout/{transaction.Id}/result"), ct);

        db.PaymentAttempts.Add(new PaymentAttempt
        {
            PspTransactionId = transaction.Id,
            Stan = stan,
            PspTimestamp = pspTimestamp,
            BankPaymentId = response.PaymentId,
            PaymentUrl = response.PaymentUrl,
            AttemptedAt = pspTimestamp,
        });

        return new StartPaymentResult { PaymentUrl = response.PaymentUrl };
    }

    public Task<ProviderStatus> QueryStatusAsync(PspTransaction transaction, CancellationToken ct) =>
        Task.FromResult(ProviderStatus.Pending);

    private async Task<string> NewStanAsync(DateTimeOffset pspTimestamp, CancellationToken ct)
    {
        var dayStart = new DateTimeOffset(pspTimestamp.UtcDateTime.Date, TimeSpan.Zero);
        var dayEnd = dayStart.AddDays(1);

        for (var i = 0; i < 10; i++)
        {
            var stan = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("000000");
            var used = await db.PaymentAttempts.AnyAsync(
                a => a.Stan == stan && a.PspTimestamp >= dayStart && a.PspTimestamp < dayEnd, ct);
            if (!used)
                return stan;
        }

        throw new InvalidOperationException("Could not find a free STAN for today.");
    }
}
