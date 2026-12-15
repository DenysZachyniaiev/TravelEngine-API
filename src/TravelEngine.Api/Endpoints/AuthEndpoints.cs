using System.ComponentModel.DataAnnotations;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using TravelEngine.Api.Authentication;
using TravelEngine.Api.Contracts;
using TravelEngine.Infrastructure.Identity;
using TravelEngine.Infrastructure.Persistence;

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
        UserManager<ApplicationUser> userManager)
    {
        var email = request.Email?.Trim();
        var displayName = request.DisplayName?.Trim();
        var password = request.Password;

        var errors = new Dictionary<string, string[]>();

        if (!IsValidEmail(request.Email))
        {
            errors["email"] = ["A valid email address is required."];
        }

        if (string.IsNullOrWhiteSpace(displayName) || displayName.Length > 100
            || request.DisplayName!.Any(char.IsControl))
        {
            errors["displayName"] = ["Display name must contain between 1 and 100 valid characters."];
        }

        if (string.IsNullOrWhiteSpace(password) || password.Length is < 12 or > 128)
        {
            errors["password"] = ["Password must contain between 12 and 128 characters."];
        }

        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors);
        }

        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            UserName = email!,
            Email = email!,
            DisplayName = displayName!,
            IsPublic = false,
            CreatedAtUtc = DateTime.UtcNow
        };

        IdentityResult result;

        try
        {
            result = await userManager.CreateAsync(user, password!);
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is PostgresException
            {
                SqlState: PostgresErrorCodes.UniqueViolation,
                ConstraintName: "EmailIndex" or "UserNameIndex"
            })
        {
            return Results.NoContent();
        }

        if (result.Succeeded)
        {
            return Results.NoContent();
        }

        var identityErrors = result.Errors.ToArray();

        if (identityErrors.Length > 0 && identityErrors.All(error => error.Code is
            nameof(IdentityErrorDescriber.DuplicateEmail)
            or nameof(IdentityErrorDescriber.DuplicateUserName)))
        {
            return Results.NoContent();
        }

        var validationErrors = identityErrors
            .GroupBy(error => error.Code)
            .ToDictionary(
                group => group.Key,
                group => group.Select(error => error.Description).ToArray());

        return Results.ValidationProblem(validationErrors);
    }

    private static async Task<IResult> LoginAsync(
        LoginRequest request,
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        TravelEngineDbContext dbContext,
        JwtTokenService tokenService,
        JwtOptions jwtOptions,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        var email = request.Email?.Trim();
        var password = request.Password;

        var errors = new Dictionary<string, string[]>();

        if (!IsValidEmail(request.Email))
        {
            errors["email"] = ["A valid email address is required."];
        }

        if (string.IsNullOrEmpty(password) || password.Length > 128)
        {
            errors["password"] = ["Password must contain between 1 and 128 characters."];
        }

        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors);
        }

        var normalizedEmail = userManager.NormalizeEmail(email!);

        await using var transaction = await dbContext.Database
            .BeginTransactionAsync(cancellationToken);

        var users = await dbContext.Users
            .FromSql($"""
                SELECT * FROM "AspNetUsers"
                WHERE "NormalizedEmail" = {normalizedEmail}
                FOR UPDATE
                """)
            .AsTracking()
            .ToListAsync(cancellationToken);

        var user = users.SingleOrDefault();

        if (user is null)
        {
            return Results.Unauthorized();
        }

        var result = await signInManager.CheckPasswordSignInAsync(user, password!, lockoutOnFailure: true);

        if (!result.Succeeded)
        {
            await transaction.CommitAsync(CancellationToken.None);

            return Results.Unauthorized();
        }

        var lifetime = TimeSpan.FromDays(jwtOptions.SessionLifetimeDays);
        var session = new UserSession(user.Id, DateTime.UtcNow, lifetime);
        var accessToken = tokenService.GenerateToken(session);

        dbContext.UserSessions.Add(session);
        await dbContext.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        httpContext.Response.Headers.CacheControl = "no-store";
        httpContext.Response.Headers.Pragma = "no-cache";

        return Results.Ok(new LoginResponse("Bearer", accessToken, (int)lifetime.TotalSeconds));
    }

    private static async Task<IResult> LogoutAsync(
        ClaimsPrincipal principal,
        TravelEngineDbContext dbContext,
        CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(principal.FindFirst(JwtRegisteredClaimNames.Sub)?.Value, out var userId)
            || !Guid.TryParse(principal.FindFirst(JwtRegisteredClaimNames.Sid)?.Value, out var sessionId))
        {
            return Results.Unauthorized();
        }

        var utcNow = DateTime.UtcNow;

        await dbContext.UserSessions
            .Where(session => session.Id == sessionId
                && session.UserId == userId
                && session.RevokedAtUtc == null)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(
                    session => session.RevokedAtUtc, utcNow), cancellationToken);

        return Results.NoContent();
    }

    private static bool IsValidEmail(string? value)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Any(char.IsControl))
        {
            return false;
        }

        var email = value.Trim();

        if (email.Length > 254 || !new EmailAddressAttribute().IsValid(email))
        {
            return false;
        }

        var domain = email[(email.IndexOf('@') + 1)..];

        return !domain.Split('.').Any(string.IsNullOrEmpty);
    }
}
