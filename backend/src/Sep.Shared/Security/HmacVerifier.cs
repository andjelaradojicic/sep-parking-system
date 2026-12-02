using System.Security.Cryptography;

namespace Sep.Shared.Security;

public enum HmacVerificationResult
{
    Valid,
    Missing,
    Expired,
    Invalid,
}

public static class HmacVerifier
{
    public static readonly TimeSpan MaxSignatureAge = TimeSpan.FromSeconds(300);

    public static HmacVerificationResult Verify(
        string secret,
        string? timestampHeader,
        string? signatureHeader,
        string method,
        string pathAndQuery,
        ReadOnlySpan<byte> body,
        DateTimeOffset now)
    {
        if (string.IsNullOrEmpty(timestampHeader) || string.IsNullOrEmpty(signatureHeader))
            return HmacVerificationResult.Missing;

        if (!long.TryParse(timestampHeader, out var timestamp))
            return HmacVerificationResult.Invalid;

        if (Math.Abs(now.ToUnixTimeSeconds() - timestamp) > MaxSignatureAge.TotalSeconds)
            return HmacVerificationResult.Expired;

        byte[] provided;
        try
        {
            provided = Convert.FromBase64String(signatureHeader);
        }
        catch (FormatException)
        {
            return HmacVerificationResult.Invalid;
        }

        var expected = Convert.FromBase64String(
            HmacSignature.Compute(secret, timestamp, method, pathAndQuery, body));

        return CryptographicOperations.FixedTimeEquals(expected, provided)
            ? HmacVerificationResult.Valid
            : HmacVerificationResult.Invalid;
    }
}
