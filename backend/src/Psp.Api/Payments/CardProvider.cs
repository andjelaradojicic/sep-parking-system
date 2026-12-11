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

 
    public async Task<ProviderStatus> QueryStatusAsync(PspTransaction transaction, CancellationToken ct)
    {
        var attempt = await db.PaymentAttempts.FirstOrDefaultAsync(a => a.PspTransactionId == transaction.Id, ct);
        if (attempt is null)
            return ProviderStatus.NotFound;

        await db.Entry(transaction).Reference(t => t.Merchant).LoadAsync(ct);
        var bankStatus = await bank.GetPaymentStatusAsync(
            transaction.Merchant.BankMerchantId!, attempt.Stan, attempt.PspTimestamp, ct);

        var (status, attemptStatus) = bankStatus?.Status switch
        {
            "APPROVED" => (ProviderStatus.Approved, PaymentAttemptStatus.Approved),
            "DECLINED" or "REJECTED_BY_USER" => (ProviderStatus.Declined, PaymentAttemptStatus.Declined),
            "ERROR" => (ProviderStatus.Error, PaymentAttemptStatus.Error),
            _ => (ProviderStatus.Pending, PaymentAttemptStatus.Expired),
        };

        if (status == ProviderStatus.Approved
            && (bankStatus!.Amount != transaction.Amount || bankStatus.Currency != transaction.Currency))
            (status, attemptStatus) = (ProviderStatus.Error, PaymentAttemptStatus.Error);

        if (bankStatus is not null && status != ProviderStatus.Pending)
        {
            transaction.GlobalTransactionId = bankStatus.GlobalTransactionId;
            transaction.AcquirerTimestamp = bankStatus.AcquirerTimestamp;
        }
        attempt.Status = attemptStatus;
        attempt.CompletedAt = DateTimeOffset.UtcNow;
        return status;
    }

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
