using System.Globalization;
using Sep.Shared.Errors;

namespace Bank.Api.Cards;

internal sealed class ValidatedCard(string pan, string securityCode, string holder, int month, int year, CardScheme scheme)
{
    public string Pan { get; } = pan;
    public string SecurityCode { get; } = securityCode;
    public string Holder { get; } = holder;
    public int Month { get; } = month;
    public int Year { get; } = year;
    public CardScheme Scheme { get; } = scheme;
}

internal static class CardPaymentValidation
{
    public static ValidatedCard Validate(CardPaymentInput input, DateTimeOffset now)
    {
        var pan = (input.Pan ?? "").Replace(" ", "", StringComparison.Ordinal);
        var cvv = input.SecurityCode ?? "";
        var name = input.CardHolderName?.Trim() ?? "";
        var expiry = input.Expiry ?? "";
        var scheme = DetectScheme(pan);
        var errors = new Dictionary<string, string[]>();
        if (!Luhn(pan) || scheme is null) errors["pan"] = ["Unesi ispravan broj podržane kartice."];
        if (cvv.Length != 3 || !cvv.All(char.IsAsciiDigit)) errors["securityCode"] = ["CVV mora imati tri cifre."];
        if (name.Length is < 2 or > 26 || name.Any(char.IsControl)) errors["cardHolderName"] = ["Ime mora imati 2–26 znakova."];

        var month = 0;
        var year = 0;
        if (expiry.Length != 5 || expiry[2] != '/' || !expiry[..2].All(char.IsAsciiDigit) ||
            !expiry[3..].All(char.IsAsciiDigit) ||
            !int.TryParse(expiry[..2], NumberStyles.None, CultureInfo.InvariantCulture, out month) ||
            !int.TryParse(expiry[3..], NumberStyles.None, CultureInfo.InvariantCulture, out year) ||
            month is < 1 or > 12 || (2000 + year) * 12 + month < now.Year * 12 + now.Month)
            errors["expiry"] = ["Unesi važeći datum u formatu MM/YY."];

        if (errors.Count > 0) throw new DomainException(400, "VALIDATION_FAILED", "Podaci kartice nisu ispravni.", errors);
        return new(pan, cvv, name, month, 2000 + year, scheme!.Value);
    }

    private static CardScheme? DetectScheme(string pan)
    {
        if (pan.StartsWith('4')) return CardScheme.VISA;
        if (pan.StartsWith("9891", StringComparison.Ordinal)) return CardScheme.DINACARD;
        if (pan.Length >= 2 && pan[0] == '5' && pan[1] is >= '1' and <= '5') return CardScheme.MASTERCARD;
        return pan.Length >= 4 && int.TryParse(pan.AsSpan(0, 4), NumberStyles.None,
            CultureInfo.InvariantCulture, out var prefix) && prefix is >= 2221 and <= 2720
            ? CardScheme.MASTERCARD : null;
    }

    private static bool Luhn(string pan)
    {
        if (pan.Length is < 13 or > 19 || !pan.All(char.IsAsciiDigit)) return false;
        var sum = 0;
        for (var i = 0; i < pan.Length; i++)
        {
            var digit = pan[pan.Length - 1 - i] - '0';
            if (i % 2 == 1) digit *= 2;
            sum += digit > 9 ? digit - 9 : digit;
        }
        return sum % 10 == 0;
    }
}
