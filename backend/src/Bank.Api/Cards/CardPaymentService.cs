using System.Security.Cryptography;
using Bank.Api.Accounts;
using Bank.Api.Data;
using Bank.Api.ExchangeRates;
using Microsoft.EntityFrameworkCore;
using Sep.Shared.Errors;

namespace Bank.Api.Cards;

public sealed class CardPaymentService(BankDbContext db, CardHasher hashes, ExchangeRateService rates,
    CardNotificationSender notifications, TimeProvider clock, ILogger<CardPaymentService> logger)
{
    private const decimal MaximumAmount = 9_999_999_999_999_999.99m;

    public async Task<CardPaymentResponse> PayAsync(Guid paymentId, CardPaymentInput input, CancellationToken ct)
    {
        var initial = RequireAvailable(
            await db.PaymentRequests.AsNoTracking().SingleOrDefaultAsync(x => x.PaymentId == paymentId, ct),
            clock.GetUtcNow());
        var fields = CardPaymentValidation.Validate(input, clock.GetUtcNow());
        var card = await FindMatchingCardAsync(fields, ct);
        var conversion = card is null ? null : await ConvertToRsdAsync(initial, ct);
        var request = await AuthorizeAsync(initial.Id, card, conversion, ct);
        // The final decision is already committed; delivery cannot undo it.
        await notifications.DeliverAsync(request.Id, firstAttempt: true);
        return new(request.Status.ToString(), request.Status switch
        {
            PaymentRequestStatus.APPROVED => "Plaćanje je odobreno.",
            PaymentRequestStatus.DECLINED => "Plaćanje je odbijeno.",
            _ => "Plaćanje nije uspelo zbog greške banke."
        }, request.ReturnUrl);
    }

    private async Task<Card?> FindMatchingCardAsync(ValidatedCard fields, CancellationToken ct)
    {
        var panHash = hashes.HashPan(fields.Pan);
        var card = await db.Cards.AsNoTracking().SingleOrDefaultAsync(x => x.PanHash == panHash, ct);
        if (card is null || card.Scheme != fields.Scheme || card.ExpiryMonth != fields.Month ||
            card.ExpiryYear != fields.Year ||
            !string.Equals(card.HolderName, fields.Holder, StringComparison.OrdinalIgnoreCase))
            return null;

        var enteredCvvHash = Convert.FromHexString(hashes.HashCvv(fields.Pan, fields.SecurityCode));
        return CryptographicOperations.FixedTimeEquals(Convert.FromHexString(card.CvvHash), enteredCvvHash)
            ? card
            : null;
    }

    private sealed record ReservationAmount(decimal Rsd, decimal? ExchangeRate);

    private async Task<ReservationAmount?> ConvertToRsdAsync(PaymentRequest payment, CancellationToken ct)
    {
        if (payment.Currency == "RSD") return new(payment.Amount, null);

        try
        {
            var quote = await rates.GetRateToRsdAsync(payment.Currency, ct);
            var rate = Math.Round(quote.RateToRsd, 8, MidpointRounding.AwayFromZero);
            if (rate is > 0 and < 10_000_000_000m)
            {
                var amount = Math.Round(payment.Amount * rate, 2, MidpointRounding.AwayFromZero);
                if (amount is > 0 and <= MaximumAmount)
                    return new(amount, rate);
            }
        }
        catch (Exception ex) when (ex is DomainException or OverflowException)
        {
            // Return a final bank error, not a successful reservation without a usable exchange rate.
        }

        logger.LogWarning("Currency conversion failed for payment {PaymentId}.", payment.PaymentId);
        return null;
    }

    private async Task<PaymentRequest> AuthorizeAsync(Guid id, Card? card, ReservationAmount? conversion,
        CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var now = clock.GetUtcNow();
        var claimed = await db.PaymentRequests
            .Where(x => x.Id == id && !x.AttemptUsed && x.Status == PaymentRequestStatus.CREATED && x.ExpiresAt > now)
            .ExecuteUpdateAsync(set => set.SetProperty(x => x.AttemptUsed, true), ct);
        if (claimed == 0)
        {
            var current = await db.PaymentRequests.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct);
            RequireAvailable(current, clock.GetUtcNow());
            throw new DomainException(409, "INVALID_STATE", "Pokušaj plaćanja nije dostupan.");
        }

        var request = await db.PaymentRequests.SingleAsync(x => x.Id == id, ct);
        now = clock.GetUtcNow();
        if (request.ExpiresAt <= now)
            throw new DomainException(410, "PAYMENT_URL_EXPIRED", "Link za plaćanje je istekao.");
        request.AcquirerTimestamp = now;
        request.NotificationDueAt = now.AddSeconds(15);
        if (card is null)
        {
            request.Status = PaymentRequestStatus.DECLINED;
            request.DeclineReason = "CARD_DETAILS_MISMATCH";
        }
        else if (conversion is null)
        {
            request.Status = PaymentRequestStatus.ERROR;
            request.DeclineReason = "CONVERSION_FAILED";
        }
        else
        {
            if (conversion.ExchangeRate.HasValue)
            {
                request.AmountRsd = conversion.Rsd;
                request.ExchangeRate = conversion.ExchangeRate;
            }
            await ReserveAsync(request, card, conversion.Rsd, now, ct);
        }

        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return request;
    }

    private async Task ReserveAsync(PaymentRequest request, Card card, decimal amount, DateTimeOffset now,
        CancellationToken ct)
    {
        // The conditional update arbitrates different requests reserving funds on the same account.
        var reserved = await db.Accounts
            .Where(x => x.Id == card.AccountId && x.Balance - x.ReservedAmount >= amount)
            .ExecuteUpdateAsync(set => set.SetProperty(x => x.ReservedAmount, x => x.ReservedAmount + amount), ct);
        if (reserved == 0)
        {
            request.Status = PaymentRequestStatus.DECLINED;
            request.DeclineReason = "INSUFFICIENT_FUNDS";
            return;
        }

        request.Status = PaymentRequestStatus.APPROVED;
        request.GlobalTransactionId = $"GTX-{Guid.NewGuid():N}";
        request.CardLast4 = card.PanLast4;
        request.CardScheme = card.Scheme;
        db.AccountMovements.Add(new AccountMovement
        {
            Id = Guid.NewGuid(),
            AccountId = card.AccountId,
            Amount = -amount,
            Type = AccountMovementType.RESERVATION,
            GlobalTransactionId = request.GlobalTransactionId,
            CreatedAt = now
        });
    }

    private static PaymentRequest RequireAvailable(PaymentRequest? request, DateTimeOffset now)
    {
        if (request is null) throw new DomainException(404, "NOT_FOUND", "Zahtev za plaćanje nije pronađen.");
        if (request.AttemptUsed || request.Status is PaymentRequestStatus.APPROVED or PaymentRequestStatus.DECLINED or PaymentRequestStatus.ERROR)
            throw new DomainException(410, "PAYMENT_ATTEMPT_USED", "Pokušaj plaćanja je iskorišćen.");
        if (request.Status == PaymentRequestStatus.EXPIRED || request.ExpiresAt <= now)
            throw new DomainException(410, "PAYMENT_URL_EXPIRED", "Link za plaćanje je istekao.");
        return request;
    }
}
