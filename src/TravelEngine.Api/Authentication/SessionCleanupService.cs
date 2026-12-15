using Microsoft.EntityFrameworkCore;
using TravelEngine.Infrastructure.Persistence;

namespace TravelEngine.Api.Authentication;

internal sealed partial class SessionCleanupService(
    IServiceScopeFactory scopeFactory,
    ILogger<SessionCleanupService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromHours(1));

        try
        {
            do
            {
                try
                {
                    await CleanupAsync(stoppingToken);
                }
                catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
                {
                    LogCleanupFailed(exception);
                }
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { }
    }

    private async Task CleanupAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();

        var dbContext = scope.ServiceProvider
            .GetRequiredService<TravelEngineDbContext>();

        var utcNow = DateTime.UtcNow;

        var deletedCount = await dbContext.UserSessions
            .Where(session => session.ExpiresAtUtc <= utcNow || session.RevokedAtUtc != null)
            .ExecuteDeleteAsync(cancellationToken);

        if (deletedCount > 0)
        {
            LogSessionsDeleted(deletedCount);
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Removed {Count} expired or revoked user sessions.")]
    private partial void LogSessionsDeleted(int count);

    [LoggerMessage(Level = LogLevel.Error, Message = "User session cleanup failed.")]
    private partial void LogCleanupFailed(Exception exception);
}
