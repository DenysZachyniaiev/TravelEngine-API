using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TravelEngine.Api.Contracts;
using TravelEngine.Infrastructure.Identity;

namespace TravelEngine.Api.Services;

public sealed class ProfileService(ResourceAccessService resourceAccess, UserManager<ApplicationUser> userManager)
{
    public async Task<OwnProfileResponse?> GetOwnProfileAsync(CancellationToken cancellationToken)
    {
        return await resourceAccess.OwnedProfiles()
            .AsNoTracking()
            .Select(user => new OwnProfileResponse(
                user.Id,
                user.Email!,
                user.DisplayName,
                user.IsPublic,
                user.CreatedAtUtc))
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<(
        OwnProfileResponse? Response,
        Dictionary<string, string[]>? Errors,
        bool Conflict)> UpdateOwnProfileAsync(
        UpdateProfileRequest request,
        CancellationToken cancellationToken)
    {
        var errors = new Dictionary<string, string[]>();
        var displayName = DisplayNameValidation.ValidateAndNormalize(request.DisplayName, errors);

        if (request.IsPublic is null)
        {
            errors["isPublic"] = ["Profile visibility is required."];
        }

        if (errors.Count > 0)
        {
            return (null, errors, false);
        }

        var user = await resourceAccess.OwnedProfiles().SingleOrDefaultAsync(cancellationToken);

        if (user is null)
        {
            return (null, null, false);
        }

        user.DisplayName = displayName!;
        user.IsPublic = request.IsPublic!.Value;

        var result = await userManager.UpdateAsync(user);

        if (!result.Succeeded)
        {
            if (result.Errors.Any(error => error.Code == nameof(IdentityErrorDescriber.ConcurrencyFailure)))
            {
                return (null, null, true);
            }

            return (null, result.Errors
                .GroupBy(error => error.Code)
                .ToDictionary(
                    group => group.Key,
                    group => group.Select(
                        error => error.Description).ToArray()), false);
        }

        var response = new OwnProfileResponse(
            user.Id,
            user.Email!,
            user.DisplayName,
            user.IsPublic,
            user.CreatedAtUtc);

        return (response, null, false);
    }

    public async Task<PagedResponse<PublicProfileResponse>> GetPublicProfilesAsync(
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var query = resourceAccess.ReadableProfiles()
            .AsNoTracking()
            .Where(user => user.IsPublic);

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderBy(user => user.DisplayName)
            .ThenBy(user => user.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(user => new PublicProfileResponse(
                user.Id,
                user.DisplayName))
            .ToListAsync(cancellationToken);

        return new PagedResponse<PublicProfileResponse>(items, page, pageSize, totalCount);
    }

    public async Task<PublicProfileResponse?> GetProfileAsync(Guid userId, CancellationToken cancellationToken)
    {
        return await resourceAccess.ReadableProfiles()
            .AsNoTracking()
            .Where(user => user.Id == userId)
            .Select(user => new PublicProfileResponse(
                user.Id,
                user.DisplayName))
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<PagedResponse<TripSummaryResponse>?> GetProfileTripsAsync(
        Guid userId,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var profileExists = await resourceAccess.ReadableProfiles()
            .AnyAsync(user => user.Id == userId, cancellationToken);

        if (!profileExists)
        {
            return null;
        }

        var query = resourceAccess.ReadableTrips()
            .AsNoTracking()
            .Where(trip => trip.UserId == userId);

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(trip => trip.StartDate)
            .ThenBy(trip => trip.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(trip => new TripSummaryResponse(
                trip.Id,
                trip.Name,
                trip.Description,
                trip.StartDate,
                trip.EndDate))
            .ToListAsync(cancellationToken);

        return new PagedResponse<TripSummaryResponse>(items, page, pageSize, totalCount);
    }
}
