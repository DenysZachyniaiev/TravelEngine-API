namespace TravelEngine.Infrastructure.Identity;

public sealed class UserSession
{
    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime ExpiresAtUtc { get; private set; }
    public DateTime? RevokedAtUtc { get; private set; }

    private UserSession() { }

    public UserSession(Guid userId, DateTime utcNow, TimeSpan lifetime)
    {
        if (userId == Guid.Empty)
        {
            throw new ArgumentException("User ID cannot be empty.", nameof(userId));
        }

        if (utcNow.Kind != DateTimeKind.Utc)
        {
            throw new ArgumentException("Timestamp must be in UTC.", nameof(utcNow));
        }

        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(lifetime, TimeSpan.Zero);

        Id = Guid.NewGuid();
        UserId = userId;
        CreatedAtUtc = utcNow;
        ExpiresAtUtc = utcNow.Add(lifetime);
    }
}
