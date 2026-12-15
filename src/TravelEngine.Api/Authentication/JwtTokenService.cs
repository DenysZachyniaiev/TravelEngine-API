using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.IdentityModel.Tokens;
using TravelEngine.Infrastructure.Identity;

namespace TravelEngine.Api.Authentication;

public sealed class JwtTokenService(JwtOptions options, SymmetricSecurityKey signingKey)
{
    public string GenerateToken(UserSession session)
    {
        ArgumentNullException.ThrowIfNull(session);

        Claim[] claims =
        [
            new(JwtRegisteredClaimNames.Sub, session.UserId.ToString()),
            new(JwtRegisteredClaimNames.Sid, session.Id.ToString()),
            new(
                JwtRegisteredClaimNames.Iat,
                new DateTimeOffset(session.CreatedAtUtc)
                .ToUnixTimeSeconds()
                .ToString(CultureInfo.InvariantCulture),
                ClaimValueTypes.Integer64)
        ];

        var credentials = new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: options.Issuer,
            audience: options.Audience,
            claims: claims,
            notBefore: session.CreatedAtUtc,
            expires: session.ExpiresAtUtc,
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
