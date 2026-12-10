using Microsoft.EntityFrameworkCore;
using TravelEngine.Domain.Entities;

namespace TravelEngine.Infrastructure.Persistence;

public sealed class TravelEngineDbContext(DbContextOptions<TravelEngineDbContext> options) : DbContext(options)
{
    public DbSet<Trip> Trips => Set<Trip>();
    public DbSet<Place> Places => Set<Place>();
    public DbSet<TripPoint> TripPoints => Set<TripPoint>();
    public DbSet<TripSegment> TripSegments => Set<TripSegment>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(TravelEngineDbContext).Assembly);
    }
}
