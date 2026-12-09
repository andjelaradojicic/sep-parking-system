using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Parking.Api.Contracts;
using Parking.Api.Domain;

namespace Parking.Api.Auth;

public sealed class ParkingJwt(IConfiguration configuration)
{
    private const string Issuer = "Parking.Api";
    private const string Audience = "parking-web";

    private SymmetricSecurityKey SigningKey
    {
        get
        {
            var value = configuration["Jwt:SigningKey"];
            if (string.IsNullOrWhiteSpace(value) || Encoding.UTF8.GetByteCount(value) < 32)
                throw new InvalidOperationException("Configure Jwt:SigningKey with at least 32 bytes for Parking.Api.");

            return new SymmetricSecurityKey(Encoding.UTF8.GetBytes(value));
        }
    }

    public TokenValidationParameters ValidationParameters => new()
    {
        ValidIssuer = Issuer,
        ValidAudience = Audience,
        IssuerSigningKey = SigningKey,
        ValidateIssuerSigningKey = true,
        ValidateLifetime = true,
        ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
        ClockSkew = TimeSpan.Zero
    };

    public LoginResponse Create(ParkingUser user)
    {
        var expiresAt = DateTimeOffset.FromUnixTimeSeconds(DateTimeOffset.UtcNow.AddHours(1).ToUnixTimeSeconds());
        var token = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = Issuer,
            Audience = Audience,
            Expires = expiresAt.UtcDateTime,
            Subject = new ClaimsIdentity(
            [
                new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
                new Claim(JwtRegisteredClaimNames.Email, user.Email)
            ]),
            SigningCredentials = new SigningCredentials(SigningKey, SecurityAlgorithms.HmacSha256)
        });

        return new LoginResponse(token, expiresAt);
    }
}
