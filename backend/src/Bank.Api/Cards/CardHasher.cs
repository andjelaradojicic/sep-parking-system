using System.Security.Cryptography;
using System.Text;

namespace Bank.Api.Cards;

public sealed class CardHasher
{
    private readonly byte[] key;

    public CardHasher(IConfiguration configuration)
    {
        var secret = configuration["Bank:CardHashKey"];
        if (string.IsNullOrWhiteSpace(secret) || Encoding.UTF8.GetByteCount(secret) < 32)
            throw new InvalidOperationException("Configure Bank:CardHashKey with at least 32 bytes in Bank.Api user-secrets.");

        key = Encoding.UTF8.GetBytes(secret);
    }

    public string HashPan(string pan) => Hash(pan);

    public string HashCvv(string pan, string cvv) => Hash(pan + cvv);

    private string Hash(string value) =>
        Convert.ToHexStringLower(HMACSHA256.HashData(key, Encoding.UTF8.GetBytes(value)));
}
