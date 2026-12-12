using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Bank.Api.Mobile;

public sealed class MobileTokenService(IConfiguration config, TimeProvider clock)
{
    public (string Token, DateTimeOffset ExpiresAt) Create(BankCustomer customer)
    {
        var expiresAt = clock.GetUtcNow().AddMinutes(config.GetValue<int>("Jwt:LifetimeMinutes"));
        var token = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = config["Jwt:Issuer"],
            Audience = config["Jwt:Audience"],
            Expires = expiresAt.UtcDateTime,
            Subject = new ClaimsIdentity(
            [
                new Claim(JwtRegisteredClaimNames.Sub, customer.Id.ToString()),
                new Claim(JwtRegisteredClaimNames.Name, customer.FullName),
            ]),
            SigningCredentials = new SigningCredentials(SigningKey(config), SecurityAlgorithms.HmacSha256),
        });
        return (token, expiresAt);
    }

    public static SymmetricSecurityKey SigningKey(IConfiguration config) =>
        new(Encoding.UTF8.GetBytes(config["Jwt:SigningKey"]
            ?? throw new InvalidOperationException("Jwt:SigningKey not found in the .env file of Bank.Api.")));
}
