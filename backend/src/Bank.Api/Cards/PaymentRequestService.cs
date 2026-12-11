using System.Globalization;
using Bank.Api.Data;
using Bank.Api.Data.Configurations;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Sep.Shared.Errors;

namespace Bank.Api.Cards;

public sealed class PaymentRequestService(BankDbContext db, TimeProvider clock, IConfiguration configuration)
{
    public async Task<(CreatePaymentRequestResponse Response, bool Created)> CreateAsync(
        CreatePaymentRequest input, CancellationToken ct)
    {
        if (input.Amount <= 0 || input.Amount > 9_999_999_999_999_999.99m ||
            decimal.Round(input.Amount, 2) != input.Amount || input.PspTimestamp == default)
            throw Invalid("Amount or PSP timestamp is invalid.");

        var timestamp = DatabaseTimestamp(input.PspTimestamp);
        var existing = await FindAsync(input.BankMerchantId, input.Stan, timestamp, ct);
        if (existing is not null)
            return (Replay(existing, input), false);

        var prefix = ConfiguredUrl("Bank:PspReturnUrlPrefix");
        if (!TryHttpsUrl(input.ReturnUrl, out var callback) || !IsUnderPrefix(callback!, prefix))
            throw Invalid("Return URL must be under the configured PSP checkout path.");

        var now = clock.GetUtcNow();
        if (input.ExpiresAt <= now)
            throw Invalid("The PSP transaction must not be expired.");
        if (!await db.BankMerchants.AnyAsync(x => x.BankMerchantId == input.BankMerchantId, ct))
            throw Invalid("Unknown bank merchant.");

        var maximumExpiry = now.AddMinutes(10);
        var request = new PaymentRequest
        {
            Id = Guid.NewGuid(),
            PaymentId = Guid.NewGuid(),
            BankMerchantId = input.BankMerchantId,
            Stan = input.Stan,
            PspTimestamp = timestamp,
            Amount = input.Amount,
            Currency = input.Currency,
            ReturnUrl = input.ReturnUrl,
            CreatedAt = now,
            ExpiresAt = DatabaseTimestamp(input.ExpiresAt < maximumExpiry ? input.ExpiresAt : maximumExpiry)
        };
        var response = ToResponse(request);
        db.PaymentRequests.Add(request);
        try
        {
            await db.SaveChangesAsync(ct);
            return (response, true);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException
            { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: PaymentRequestConfiguration.RequestIndex })
        {
            db.Entry(request).State = EntityState.Detached;
            existing = await FindAsync(input.BankMerchantId, input.Stan, timestamp, ct)
                ?? throw new InvalidOperationException("Payment request could not be read after a concurrent insert.");
            return (Replay(existing, input), false);
        }
    }

    public async Task<PaymentRequestStatusResponse> GetStatusAsync(PaymentRequestLookup lookup, CancellationToken ct)
    {
        var request = await FindAsync(lookup.BankMerchantId, lookup.Stan, DatabaseTimestamp(lookup.PspTimestamp!.Value), ct)
            ?? throw NotFound();
        var status = request.Status == PaymentRequestStatus.CREATED && request.ExpiresAt <= clock.GetUtcNow()
            ? PaymentRequestStatus.EXPIRED
            : request.Status;
        return new(request.PaymentId, request.Stan, status.ToString(), request.GlobalTransactionId,
            request.AcquirerTimestamp, request.Amount, request.Currency);
    }

    public async Task<PaymentFormResponse> GetFormAsync(Guid paymentId, CancellationToken ct)
    {
        var entry = await (from request in db.PaymentRequests.AsNoTracking()
            join merchant in db.BankMerchants on request.BankMerchantId equals merchant.BankMerchantId
            where request.PaymentId == paymentId
            select new { Request = request, merchant.Name }).SingleOrDefaultAsync(ct) ?? throw NotFound();
        var payment = entry.Request;
        if (payment.AttemptUsed || payment.Status is PaymentRequestStatus.APPROVED or PaymentRequestStatus.DECLINED or PaymentRequestStatus.ERROR)
            throw new DomainException(410, "PAYMENT_ATTEMPT_USED", "The payment attempt was already used.");
        if (payment.Status == PaymentRequestStatus.EXPIRED || payment.ExpiresAt <= clock.GetUtcNow())
            throw new DomainException(410, "PAYMENT_URL_EXPIRED", "The payment link has expired.");
        return new(paymentId, entry.Name, payment.Amount, payment.Currency,
            Enum.GetNames<CardScheme>(), payment.ExpiresAt, payment.Amount.ToString("F2", CultureInfo.InvariantCulture));
    }

    private Task<PaymentRequest?> FindAsync(string merchant, string stan, DateTimeOffset timestamp, CancellationToken ct) =>
        db.PaymentRequests.AsNoTracking().SingleOrDefaultAsync(x =>
            x.BankMerchantId == merchant && x.Stan == stan && x.PspTimestamp == timestamp, ct);

    private CreatePaymentRequestResponse Replay(PaymentRequest request, CreatePaymentRequest input)
    {
        if (request.Amount != input.Amount || request.Currency != input.Currency || request.ReturnUrl != input.ReturnUrl)
            throw new DomainException(409, "DUPLICATE_ORDER", "The transaction key already has different payment details.");
        return ToResponse(request);
    }

    private CreatePaymentRequestResponse ToResponse(PaymentRequest request)
    {
        var url = ConfiguredUrl("Bank:PaymentFormBaseUrl");
        return new(request.PaymentId, $"{url.AbsoluteUri.TrimEnd('/')}/{request.PaymentId:D}", request.ExpiresAt);
    }

    private Uri ConfiguredUrl(string key) =>
        TryHttpsUrl(configuration[key], out var url) && string.IsNullOrEmpty(url!.Query)
            ? url
            : throw new InvalidOperationException($"Configure '{key}' as an absolute HTTPS URL.");

    private static bool TryHttpsUrl(string? value, out Uri? url) =>
        Uri.TryCreate(value, UriKind.Absolute, out url) && url.Scheme == Uri.UriSchemeHttps &&
        string.IsNullOrEmpty(url.UserInfo) && string.IsNullOrEmpty(url.Fragment);

    // PostgreSQL stores microseconds; the initial response and later replay must match.
    private static DateTimeOffset DatabaseTimestamp(DateTimeOffset value) =>
        new(value.UtcTicks - value.UtcTicks % TimeSpan.TicksPerMicrosecond, TimeSpan.Zero);

    private static bool IsUnderPrefix(Uri callback, Uri prefix)
    {
        var path = Uri.UnescapeDataString(callback.AbsolutePath);
        var allowedPath = Uri.UnescapeDataString(prefix.AbsolutePath).TrimEnd('/') + "/";
        return callback.IdnHost.Equals(prefix.IdnHost, StringComparison.OrdinalIgnoreCase) &&
            callback.Port == prefix.Port &&
            path.StartsWith(allowedPath, StringComparison.Ordinal) &&
            !path.Contains('\\') && !path.Split('/').Any(segment => segment is "." or "..");
    }

    private static DomainException Invalid(string title) => new(400, "VALIDATION_FAILED", title);
    private static DomainException NotFound() => new(404, "NOT_FOUND", "Payment request not found.");
}
