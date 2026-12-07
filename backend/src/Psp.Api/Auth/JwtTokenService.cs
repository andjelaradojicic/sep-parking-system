using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Psp.Api.Auth;

public class JwtTokenService(IConfiguration config)
{
    public (string Token, DateTimeOffset ExpiresAt) Create(Guid subjectId, string name, string role)
    {
        var expiresAt = DateTimeOffset.UtcNow.AddMinutes(config.GetValue<int>("Jwt:LifetimeMinutes"));

        var token = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = config["Jwt:Issuer"],
            Audience = config["Jwt:Audience"],
            Expires = expiresAt.UtcDateTime,
            Subject = new ClaimsIdentity(
            [
                new Claim(JwtRegisteredClaimNames.Sub, subjectId.ToString()),
                new Claim(JwtRegisteredClaimNames.Name, name),
                new Claim("role", role),
            ]),
            SigningCredentials = new SigningCredentials(SigningKey(config), SecurityAlgorithms.HmacSha256),
        });

        return (token, expiresAt);
    }

    public static SymmetricSecurityKey SigningKey(IConfiguration config) =>
        new(Encoding.UTF8.GetBytes(config["Jwt:SigningKey"]
            ?? throw new InvalidOperationException("Jwt:SigningKey not found in the .env file of Psp.Api.")));
}
