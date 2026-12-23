using TravelEngine.Api.Authorization;
using TravelEngine.Api.Contracts;
using TravelEngine.Api.Services;

namespace TravelEngine.Api.Endpoints;

public static class ProfileEndpoints
{
    public static void MapProfileEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/profiles")
            .WithTags("Profiles")
            .RequireAuthorization(AuthorizationPolicies.UserAccess);

        group.AddEndpointFilter(async (context, next) =>
        {
            context.HttpContext.Response.Headers.CacheControl = "no-store";

            return await next(context);
        });

        group.MapGet("/me", GetOwnProfileAsync)
            .Produces<OwnProfileResponse>()
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status404NotFound);

        group.MapPut("/me", UpdateOwnProfileAsync)
            .Produces<OwnProfileResponse>()
            .ProducesValidationProblem()
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status409Conflict);

        group.MapGet("/", GetPublicProfilesAsync)
            .Produces<PagedResponse<PublicProfileResponse>>()
            .ProducesValidationProblem()
            .Produces(StatusCodes.Status401Unauthorized);

        group.MapGet("/{userId:guid}", GetProfileAsync)
            .Produces<PublicProfileResponse>()
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status404NotFound);

        group.MapGet("/{userId:guid}/trips", GetProfileTripsAsync)
            .Produces<PagedResponse<TripSummaryResponse>>()
            .ProducesValidationProblem()
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status404NotFound);
    }

    private static async Task<IResult> GetOwnProfileAsync(
        ProfileService profileService,
        CancellationToken cancellationToken)
    {
        var response = await profileService.GetOwnProfileAsync(cancellationToken);

        return response is null
            ? Results.NotFound()
            : Results.Ok(response);
    }

    private static async Task<IResult> UpdateOwnProfileAsync(
        UpdateProfileRequest request,
        ProfileService profileService,
        CancellationToken cancellationToken)
    {
        var (response, errors, conflict) =
            await profileService.UpdateOwnProfileAsync(request, cancellationToken);

        if (errors is not null)
        {
            return Results.ValidationProblem(errors);
        }

        if (conflict)
        {
            return Results.Conflict();
        }

        return response is null
            ? Results.NotFound()
            : Results.Ok(response);
    }

    private static async Task<IResult> GetPublicProfilesAsync(
        ProfileService profileService,
        CancellationToken cancellationToken,
        int page = 1,
        int pageSize = 20)
    {
        var errors = ValidatePagination(page, pageSize);

        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors);
        }

        var response = await profileService.GetPublicProfilesAsync(page, pageSize, cancellationToken);

        return Results.Ok(response);
    }

    private static async Task<IResult> GetProfileAsync(
        Guid userId,
        ProfileService profileService,
        CancellationToken cancellationToken)
    {
        var response = await profileService.GetProfileAsync(userId, cancellationToken);

        return response is null
            ? Results.NotFound()
            : Results.Ok(response);
    }

    private static async Task<IResult> GetProfileTripsAsync(
        Guid userId,
        ProfileService profileService,
        CancellationToken cancellationToken,
        int page = 1,
        int pageSize = 20)
    {
        var errors = ValidatePagination(page, pageSize);

        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors);
        }

        var response = await profileService.GetProfileTripsAsync(userId, page, pageSize, cancellationToken);

        return response is null
            ? Results.NotFound()
            : Results.Ok(response);
    }

    private static Dictionary<string, string[]> ValidatePagination(int page, int pageSize)
    {
        var errors = new Dictionary<string, string[]>();

        if (page < 1)
        {
            errors["page"] = ["Page must be greater than or equal to 1."];
        }

        if (pageSize is < 1 or > 100)
        {
            errors["pageSize"] = ["Page size must be between 1 and 100."];
        }

        if (errors.Count == 0 && ((long)page - 1) * pageSize > int.MaxValue)
        {
            errors["page"] = ["Page number is too large."];
        }

        return errors;
    }
}
