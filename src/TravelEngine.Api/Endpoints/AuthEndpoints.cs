using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using TravelEngine.Api.Contracts;
using TravelEngine.Api.Services;

namespace TravelEngine.Api.Endpoints;

public static class AuthEndpoints
{
    public static RouteGroupBuilder MapAuthEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/auth")
            .WithTags("Authentication");

        group.MapPost("/register", RegisterAsync)
            .AllowAnonymous()
            .WithName("Register")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesValidationProblem();

        group.MapPost("/login", LoginAsync)
            .AllowAnonymous()
            .WithName("Login")
            .Produces<LoginResponse>()
            .ProducesValidationProblem()
            .Produces(StatusCodes.Status401Unauthorized);

        group.MapPost("/logout", LogoutAsync)
            .RequireAuthorization()
            .WithName("Logout")
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status401Unauthorized);

        return group;
    }

    private static async Task<IResult> RegisterAsync(
        RegisterRequest request,
        AuthService authService,
        CancellationToken cancellationToken)
    {
        var errors = await authService.RegisterAsync(request, cancellationToken);

        return errors is null ? Results.NoContent() : Results.ValidationProblem(errors);
    }

    private static async Task<IResult> LoginAsync(
        LoginRequest request,
        AuthService authService,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        var (response, errors) = await authService.LoginAsync(request, cancellationToken);

        if (errors is not null)
        {
            return Results.ValidationProblem(errors);
        }

        if (response is null)
        {
            return Results.Unauthorized();
        }

        httpContext.Response.Headers.CacheControl = "no-store";
        httpContext.Response.Headers.Pragma = "no-cache";

        return Results.Ok(response);
    }

    private static async Task<IResult> LogoutAsync(
        ClaimsPrincipal principal,
        AuthService authService,
        CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(principal.FindFirst(JwtRegisteredClaimNames.Sub)?.Value, out var userId)
            || !Guid.TryParse(principal.FindFirst(JwtRegisteredClaimNames.Sid)?.Value, out var sessionId))
        {
            return Results.Unauthorized();
        }

        await authService.LogoutAsync(userId, sessionId, cancellationToken);

        return Results.NoContent();
    }
}
