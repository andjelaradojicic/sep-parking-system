using System.ComponentModel.DataAnnotations;

namespace Bank.Api.Mobile;

public sealed record MobileLoginRequest([Required] string Username, [Required] string Password);

public sealed record MobileLoginResponse(string AccessToken, DateTimeOffset ExpiresAt, string FullName);

public sealed record MobileAccountResponse(string AccountNumber, string OwnerName, string Currency,
    decimal Balance, decimal Available);

public sealed record QrPreviewRequest([Required] string Payload);

public sealed record QrPreviewResponse(string RecipientName, string RecipientAccount, decimal Amount, string Currency,
    string PaymentCode, string? Purpose, string Reference, bool AlreadyPaid);

public sealed record QrPayRequest([Required] string Payload, [Required] bool? Confirm);

public sealed record QrPayResponse(string Status, string? GlobalTransactionId, decimal NewBalance);

public sealed record QrPaymentStatusResponse(string Reference, string Status, string? GlobalTransactionId,
    DateTimeOffset? AcquirerTimestamp, decimal AmountRsd);
