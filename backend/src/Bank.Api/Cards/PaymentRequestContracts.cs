using System.ComponentModel.DataAnnotations;

namespace Bank.Api.Cards;

/// <summary>Merchant transaction details signed by the PSP.</summary>
public sealed record CreatePaymentRequest(
    [Required, StringLength(64)] string BankMerchantId,
    decimal Amount,
    [Required, RegularExpression("RSD|EUR")] string Currency,
    [Required, RegularExpression("[0-9]{6}")] string Stan,
    DateTimeOffset PspTimestamp,
    DateTimeOffset ExpiresAt,
    [Required, StringLength(2048)] string ReturnUrl);

/// <summary>Identifies the transaction when the PSP polls its status.</summary>
public sealed record PaymentRequestLookup(
    [Required, StringLength(64)] string BankMerchantId,
    [Required, RegularExpression("[0-9]{6}")] string Stan,
    [Required] DateTimeOffset? PspTimestamp);

/// <summary>Checkout link and its fixed expiration time.</summary>
public sealed record CreatePaymentRequestResponse(Guid PaymentId, string PaymentUrl, DateTimeOffset ExpiresAt);

/// <summary>Transaction state returned to the PSP.</summary>
public sealed record PaymentRequestStatusResponse(Guid PaymentId, string Stan, string Status,
    string? GlobalTransactionId, DateTimeOffset? AcquirerTimestamp, decimal Amount, string Currency);

/// <summary>Read-only payment information for the card form.</summary>
public sealed record PaymentFormResponse(Guid PaymentId, string MerchantName, decimal Amount, string Currency,
    string[] AcceptedSchemes, DateTimeOffset ExpiresAt, string AmountDecimal);
