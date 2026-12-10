using System.Globalization;
using System.Text.RegularExpressions;

namespace Sep.Shared.Ips;

public static partial class IpsQrCode
{
    private static readonly string[] SupportedTags = ["K", "V", "C", "R", "N", "I", "P", "SF", "S", "RO"];
    private static readonly string[] RequiredTags = ["K", "V", "C", "R", "N", "I", "SF"];

    public static string Generate(IpsQrData data)
    {
        var parts = new List<string>
        {
            "K:PR",
            "V:01",
            "C:1",
            $"R:{data.Account}",
            $"N:{data.RecipientName}",
            $"I:RSD{data.AmountRsd.ToString("0.00", CultureInfo.InvariantCulture).Replace('.', ',')}",
            $"SF:{data.PaymentCode}",
        };
        if (!string.IsNullOrEmpty(data.Purpose))
            parts.Add($"S:{data.Purpose}");
        if (!string.IsNullOrEmpty(data.Reference))
            parts.Add($"RO:{data.Reference}");

        return string.Join('|', parts);
    }

    public static IpsQrParseResult Parse(string? payload)
    {
        var errors = new List<IpsQrError>();
        if (string.IsNullOrWhiteSpace(payload))
            return new IpsQrParseResult(null, [new IpsQrError("QR_EMPTY", "Payload is empty.")]);

        var tags = new Dictionary<string, string>();
        foreach (var part in payload.Split('|'))
        {
            var separator = part.IndexOf(':');
            if (separator <= 0)
            {
                errors.Add(new("QR_MALFORMED_PAIR", $"'{part}' is not a tag:value pair."));
                continue;
            }

            var tag = part[..separator];
            var value = part[(separator + 1)..];
            if (!SupportedTags.Contains(tag))
            {
                errors.Add(new("QR_UNKNOWN_TAG", $"Tag '{tag}' is not supported."));
                continue;
            }
            if (!tags.TryAdd(tag, value))
                errors.Add(new("QR_DUPLICATE_TAG", $"Tag '{tag}' appears more than once."));
        }

        foreach (var tag in RequiredTags.Where(t => !tags.ContainsKey(t)))
            errors.Add(new("QR_MISSING_TAG", $"Required tag '{tag}' is missing."));

        ValidateValues(tags, errors);

        if (errors.Count > 0)
            return new IpsQrParseResult(null, errors);

        return new IpsQrParseResult(new IpsQrData
        {
            Account = tags["R"],
            RecipientName = tags["N"],
            AmountRsd = ParseAmount(tags["I"])!.Value,
            PaymentCode = tags["SF"],
            Purpose = tags.GetValueOrDefault("S"),
            Reference = tags.GetValueOrDefault("RO"),
        }, errors);
    }

    private static void ValidateValues(Dictionary<string, string> tags, List<IpsQrError> errors)
    {
        if (tags.TryGetValue("K", out var k) && k != "PR")
            errors.Add(new("QR_UNSUPPORTED_TYPE", "Only type 'PR' is supported."));
        if (tags.TryGetValue("V", out var v) && v != "01")
            errors.Add(new("QR_UNSUPPORTED_VERSION", "Only version '01' is supported."));
        if (tags.TryGetValue("C", out var c) && c != "1")
            errors.Add(new("QR_UNSUPPORTED_CHARSET", "Only character set '1' (UTF-8) is supported."));

        if (tags.TryGetValue("R", out var account))
        {
            if (!AccountPattern().IsMatch(account))
                errors.Add(new("QR_ACCOUNT_FORMAT", "Account must have exactly 18 digits."));
            else if (!Mod97.IsValid(account))
                errors.Add(new("QR_ACCOUNT_CHECKSUM", "Account check digits are invalid."));
        }

        if (tags.TryGetValue("N", out var name) && (name.Length is < 1 or > 70))
            errors.Add(new("QR_NAME_LENGTH", "Recipient name must have 1 to 70 characters."));

        if (tags.TryGetValue("I", out var amountText))
        {
            var amount = ParseAmount(amountText);
            if (amount is null)
                errors.Add(new("QR_AMOUNT_FORMAT", "Amount must look like RSD123,45."));
            else if (amount <= 0)
                errors.Add(new("QR_AMOUNT_NOT_POSITIVE", "Amount must be greater than zero."));
        }

        if (tags.TryGetValue("SF", out var paymentCode) && !PaymentCodePattern().IsMatch(paymentCode))
            errors.Add(new("QR_PAYMENT_CODE", "Payment code must have 3 digits starting with 1 or 2."));

        if (tags.TryGetValue("S", out var purpose) && purpose.Length > 35)
            errors.Add(new("QR_PURPOSE_LENGTH", "Purpose can have at most 35 characters."));

        if (tags.TryGetValue("RO", out var reference) && !IsValidReference(reference))
            errors.Add(new("QR_REFERENCE_FORMAT", "Reference must be a 2-digit model followed by up to 22 digits or dashes."));
    }

    private static decimal? ParseAmount(string value)
    {
        var match = AmountPattern().Match(value);
        if (!match.Success)
            return null;
        return decimal.Parse($"{match.Groups[1].Value}.{match.Groups[2].Value}", CultureInfo.InvariantCulture);
    }

    private static bool IsValidReference(string reference)
    {
        var match = ReferencePattern().Match(reference);
        if (!match.Success)
            return false;

        if (match.Groups[1].Value != "97")
            return true;

        var digits = match.Groups[2].Value.Replace("-", "");
        return digits.Length > 2 && Mod97.IsValid(digits[2..] + digits[..2]);
    }

    [GeneratedRegex(@"^\d{18}$")]
    private static partial Regex AccountPattern();

    [GeneratedRegex(@"^RSD(\d{1,15}),(\d{1,2})$")]
    private static partial Regex AmountPattern();

    [GeneratedRegex(@"^[12]\d{2}$")]
    private static partial Regex PaymentCodePattern();

    [GeneratedRegex(@"^(\d{2})([\d-]{1,22})$")]
    private static partial Regex ReferencePattern();
}
