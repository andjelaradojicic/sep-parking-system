using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;

namespace Psp.Api.Notifications;

public class NotificationSecretProtector(IDataProtectionProvider provider)
{
    private readonly IDataProtector protector = provider.CreateProtector("Psp.MerchantNotificationSecret");

    public static string NewSecret() => Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(32));

    public string Protect(string secret) => protector.Protect(secret);

    public string Unprotect(string encrypted) => protector.Unprotect(encrypted);
}
