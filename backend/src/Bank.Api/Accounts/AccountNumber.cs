using System.Globalization;
using Sep.Shared.Ips;

namespace Bank.Api.Accounts;

public static class AccountNumber
{
    public static string Generate(int bankCode, long sequence)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(bankCode);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(bankCode, 999);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(sequence);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(sequence, 9_999_999_999_999L);

        return Mod97.BuildAccountNumber(
            bankCode.ToString("D3", CultureInfo.InvariantCulture),
            sequence.ToString(CultureInfo.InvariantCulture));
    }
}
