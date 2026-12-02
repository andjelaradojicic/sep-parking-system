using System.Security.Cryptography;
using System.Text;

namespace Sep.Shared.Security;

public static class HmacSignature
{
    public const string TimestampHeader = "X-Timestamp";
    public const string SignatureHeader = "X-Signature";

    public static string Compute(string secret, long timestamp, string method, string pathAndQuery, ReadOnlySpan<byte> body)
    {
        var bodyHash = Convert.ToHexStringLower(SHA256.HashData(body));
        var canonical = $"{timestamp}\n{method.ToUpperInvariant()}\n{pathAndQuery}\n{bodyHash}";
        var mac = HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), Encoding.UTF8.GetBytes(canonical));
        return Convert.ToBase64String(mac);
    }
}
