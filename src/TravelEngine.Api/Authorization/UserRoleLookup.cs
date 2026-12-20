using Microsoft.EntityFrameworkCore;
using TravelEngine.Infrastructure.Identity;
using TravelEngine.Infrastructure.Persistence;

namespace TravelEngine.Api.Authorization;

internal static class UserRoleLookup
{
    internal static async Task<string?> GetSupportedRoleAsync(
        TravelEngineDbContext dbContext,
        Guid userId,
        CancellationToken cancellationToken)
    {
        var roles = await (
            from userRole in dbContext.UserRoles
            join role in dbContext.Roles on userRole.RoleId equals role.Id
            where userRole.UserId == userId
            select role.Name
        )
        .Take(2)
        .ToListAsync(cancellationToken);

        return roles is [ApplicationRoles.User or ApplicationRoles.Admin] ? roles[0] : null;
    }
}
