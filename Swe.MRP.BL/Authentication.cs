using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Swe.MRP.BL;
using Swe.MRP.BL.Model;

namespace Swe.MRP.BL;

public static class Authentication
{
    private static readonly string _secret = EnvReader.GetString("JWT_SECRET");
    private static readonly SymmetricSecurityKey _key = new(Encoding.ASCII.GetBytes(_secret));
    public static string CreateToken(User user)
    {
        const int validityHours = 1;

        JsonWebTokenHandler handler = new();
        SecurityTokenDescriptor descriptor = new()
        {
            Subject = new ClaimsIdentity([
                new(JwtRegisteredClaimNames.Sub, user.Name)
            ]),
            Expires = DateTime.UtcNow.AddHours(validityHours),
            SigningCredentials = new(_key, SecurityAlgorithms.HmacSha256Signature)
        };

        string token = handler.CreateToken(descriptor);
        return token;
    }

    public static string? UserFromToken(string token)
    {
        TokenValidationResult result = new JsonWebTokenHandler().ValidateTokenAsync(token, new TokenValidationParameters
        {
            IssuerSigningKey = _key,
            ValidateIssuer = false,
            ValidateAudience = false,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero // bypass standard 5min grace period
        }).GetAwaiter().GetResult();

        return result.IsValid ? (string)result.Claims[JwtRegisteredClaimNames.Sub] : null;
    }
}
