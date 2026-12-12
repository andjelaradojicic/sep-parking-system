using System.ComponentModel.DataAnnotations;

namespace Bank.Api.Mobile;

public sealed record MobileLoginRequest([Required] string Username, [Required] string Password);

public sealed record MobileLoginResponse(string AccessToken, DateTimeOffset ExpiresAt, string FullName);

public sealed record MobileAccountResponse(string AccountNumber, string OwnerName, string Currency,
    decimal Balance, decimal Available);
