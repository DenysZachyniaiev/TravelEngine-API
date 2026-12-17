using TravelEngine.Domain.Entities;
using TravelEngine.Infrastructure.Identity;
using TravelEngine.Infrastructure.Persistence;

namespace TravelEngine.Api.Services;

public sealed class ResourceAccessService(
    TravelEngineDbContext dbContext,
    CurrentUserService currentUser)
{
    public IQueryable<ApplicationUser> ReadableProfiles()
    {
        var userId = currentUser.GetUserId();

        return dbContext.Users.Where(user => user.Id == userId || user.IsPublic);
    }

    public IQueryable<ApplicationUser> OwnedProfiles()
    {
        var userId = currentUser.GetUserId();

        return dbContext.Users.Where(user => user.Id == userId);
    }

    public IQueryable<Trip> ReadableTrips()
    {
        var readableUserIds = ReadableProfiles().Select(user => user.Id);

        return dbContext.Trips.Where(trip => readableUserIds.Contains(trip.UserId));
    }

    public IQueryable<Trip> OwnedTrips()
    {
        var userId = currentUser.GetUserId();

        return dbContext.Trips.Where(trip => trip.UserId == userId);
    }

    public IQueryable<Place> OwnedPlaces()
    {
        var userId = currentUser.GetUserId();

        return dbContext.Places.Where(place => place.UserId == userId);
    }
}
