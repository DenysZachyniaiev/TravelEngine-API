using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using TravelEngine.Domain.Entities;
using TravelEngine.Infrastructure.Identity;

namespace TravelEngine.Infrastructure.Persistence;

public sealed class TravelEngineDbContext(DbContextOptions<TravelEngineDbContext> options)
    : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>(options)
{
    public DbSet<Trip> Trips => Set<Trip>();
    public DbSet<Place> Places => Set<Place>();
    public DbSet<TripPoint> TripPoints => Set<TripPoint>();
    public DbSet<TripSegment> TripSegments => Set<TripSegment>();
    public DbSet<UserSession> UserSessions => Set<UserSession>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.ApplyConfigurationsFromAssembly(typeof(TravelEngineDbContext).Assembly);
    }
}
