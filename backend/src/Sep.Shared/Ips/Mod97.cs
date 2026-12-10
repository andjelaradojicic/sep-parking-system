namespace Sep.Shared.Ips;

public static class Mod97
{
    public static int Remainder(string digits)
    {
        var remainder = 0;
        foreach (var c in digits)
            remainder = (remainder * 10 + (c - '0')) % 97;
        return remainder;
    }

    public static string CheckDigits(string digits) =>
        (98 - Remainder(digits + "00")).ToString("00");

    public static bool IsValid(string digitsWithCheck) =>
        digitsWithCheck.Length > 2 && digitsWithCheck.All(char.IsAsciiDigit) && Remainder(digitsWithCheck) == 1;

    public static string BuildAccountNumber(string bankCode, string accountPart)
    {
        var body = bankCode + accountPart.PadLeft(13, '0');
        return body + CheckDigits(body);
    }
}
