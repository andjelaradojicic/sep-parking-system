using System.Security.Cryptography;
using Psp.Api.Data;
using Psp.Api.Domain;
using QRCoder;
using Sep.Shared.Errors;
using Sep.Shared.Ips;

namespace Psp.Api.Payments;

public class QrProvider(PspDbContext db, BankClient bank) : IPaymentMethodProvider
{
    public const string MethodCode = "QR";
    private const string PaymentCode = "289";
    private const int MaxPurposeLength = 35;

    public string Code => MethodCode;

    public async Task<StartPaymentResult> StartAsync(PspTransaction transaction, CancellationToken ct)
    {
        var merchant = transaction.Merchant;
        if (merchant.BankAccountNumber is null || merchant.RecipientName is null)
            throw new DomainException(409, "METHOD_NOT_ACTIVE", "Merchant has no bank account for QR payments.");

        var rate = await bank.GetExchangeRateAsync(transaction.Currency, ct);
        var amountRsd = Math.Round(transaction.Amount * rate.RateToRsd, 2, MidpointRounding.AwayFromZero);

        var payload = IpsQrCode.Generate(new IpsQrData
        {
            Account = merchant.BankAccountNumber,
            RecipientName = merchant.RecipientName,
            AmountRsd = amountRsd,
            PaymentCode = PaymentCode,
            Purpose = Purpose(transaction.Description),
            Reference = NewReference(),
        });

        var check = IpsQrCode.Parse(payload);
        if (!check.IsValid)
            throw new DomainException(500, "QR_INVALID",
                $"Generated QR payload is invalid: {string.Join(", ", check.Errors.Select(e => e.Code))}.");

        db.QrPayments.Add(new QrPaymentData
        {
            PspTransactionId = transaction.Id,
            QrPayload = payload,
            Reference = check.Data!.Reference!,
            OriginalAmount = transaction.Amount,
            OriginalCurrency = transaction.Currency,
            ExchangeRate = rate.RateToRsd,
            ExchangeRateSource = rate.Source,
            AmountRsd = amountRsd,
            ExpiresAt = transaction.ExpiresAt,
        });

        return new StartPaymentResult { QrPayload = payload, QrImageBase64 = ToPngBase64(payload) };
    }

    public Task<ProviderStatus> QueryStatusAsync(PspTransaction transaction, CancellationToken ct) =>
        Task.FromResult(ProviderStatus.Pending);

    public static string ToPngBase64(string payload)
    {
        using var generator = new QRCodeGenerator();
        using var data = generator.CreateQrCode(payload, QRCodeGenerator.ECCLevel.M);
        return Convert.ToBase64String(new PngByteQRCode(data).GetGraphic(8));
    }

    private static string Purpose(string? description)
    {
        var purpose = string.IsNullOrWhiteSpace(description) ? "Payment" : description.Replace('|', ' ').Trim();
        return purpose.Length <= MaxPurposeLength ? purpose : purpose[..MaxPurposeLength];
    }

    private static string NewReference() =>
        "00" + RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("000000")
             + RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("000000");
}
