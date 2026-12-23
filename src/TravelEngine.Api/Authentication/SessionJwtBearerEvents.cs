using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using TravelEngine.Api.Authorization;
using TravelEngine.Infrastructure.Persistence;

namespace TravelEngine.Api.Authentication;

public sealed class SessionJwtBearerEvents(TravelEngineDbContext dbContext) : JwtBearerEvents
{
    public override async Task TokenValidated(TokenValidatedContext context)
    {
        if (context.Principal?.Identity is not ClaimsIdentity identity
            || !Guid.TryParse(identity.FindFirst(JwtRegisteredClaimNames.Sub)?.Value, out var userId)
            || !Guid.TryParse(identity.FindFirst(JwtRegisteredClaimNames.Sid)?.Value, out var sessionId)
            || userId == Guid.Empty
            || sessionId == Guid.Empty)
        {
            context.Fail("Invalid token claims.");

            return;
        }

        var session = await (
            from userSession in dbContext.UserSessions.AsNoTracking()
            join user in dbContext.Users on userSession.UserId equals user.Id
            where userSession.Id == sessionId && userSession.UserId == userId
            select new
            {
                userSession.ExpiresAtUtc,
                userSession.RevokedAtUtc,
                user.LockoutEnabled,
                user.LockoutEnd
            })
            .SingleOrDefaultAsync(context.HttpContext.RequestAborted);

        var utcNow = DateTime.UtcNow;

        if (session is null || session.RevokedAtUtc is not null || session.ExpiresAtUtc <= utcNow
            || (session.LockoutEnabled && session.LockoutEnd > new DateTimeOffset(utcNow)))
        {
            context.Fail("Invalid or inactive session.");

            return;
        }

        var role = await UserRoleLookup.GetSupportedRoleAsync(
            dbContext, userId, context.HttpContext.RequestAborted);

        if (role is null)
        {
            context.Fail("Invalid user role.");

            return;
        }

        foreach (var claim in identity.FindAll(identity.RoleClaimType).ToArray())
        {
            identity.RemoveClaim(claim);
        }

        identity.AddClaim(new Claim(identity.RoleClaimType, role));
    }
}
