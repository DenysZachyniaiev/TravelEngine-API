using Microsoft.EntityFrameworkCore;
using TravelEngine.Infrastructure.Persistence;

namespace TravelEngine.Infrastructure.Identity;

public sealed class UserDeletionService(TravelEngineDbContext dbContext)
{
    public async Task<bool> DeleteAsync(Guid userId, CancellationToken cancellationToken)
    {
        await using var transaction = await dbContext.Database
            .BeginTransactionAsync(cancellationToken);

        var userIds = await dbContext.Database
            .SqlQuery<Guid>($"""
                SELECT "Id" AS "Value" FROM "AspNetUsers"
                WHERE "Id" = {userId}
                FOR UPDATE
                """)
            .ToListAsync(cancellationToken);

        if (userIds.Count == 0)
        {
            return false;
        }

        await dbContext.Trips
            .Where(trip => trip.UserId == userId)
            .ExecuteDeleteAsync(cancellationToken);

        var deletedCount = await dbContext.Users
            .Where(user => user.Id == userId)
            .ExecuteDeleteAsync(cancellationToken);

        if (deletedCount != 1)
        {
            return false;
        }

        await transaction.CommitAsync(cancellationToken);

        return true;
    }
}
