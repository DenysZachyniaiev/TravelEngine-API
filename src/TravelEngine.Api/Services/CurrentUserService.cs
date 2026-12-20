using System.IdentityModel.Tokens.Jwt;
using TravelEngine.Infrastructure.Identity;

namespace TravelEngine.Api.Services;

public sealed class CurrentUserService(IHttpContextAccessor httpContextAccessor)
{
    public Guid GetUserId()
    {
        var principal = httpContextAccessor.HttpContext?.User;

        if (principal?.Identity?.IsAuthenticated != true
            || !Guid.TryParse(principal.FindFirst(JwtRegisteredClaimNames.Sub)?.Value, out var userId)
            || userId == Guid.Empty)
        {
            throw new InvalidOperationException("Invalid authenticated user.");
        }

        return userId;
    }

    public bool IsAdmin()
    {
        return httpContextAccessor.HttpContext?.User.IsInRole(ApplicationRoles.Admin) == true;
    }
}
