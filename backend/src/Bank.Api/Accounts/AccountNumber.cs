using System.Globalization;

namespace Bank.Api.Accounts;

public static class AccountNumber
{
    public static string Generate(int bankCode, long sequence)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(bankCode);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(bankCode, 999);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(sequence);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(sequence, 9_999_999_999_999L);

        var digits = string.Create(CultureInfo.InvariantCulture, $"{bankCode:D3}{sequence:D13}");
        var checksum = 98 - long.Parse(digits, CultureInfo.InvariantCulture) * 100 % 97;
        return string.Create(CultureInfo.InvariantCulture, $"{digits}{checksum:D2}");
    }
}
