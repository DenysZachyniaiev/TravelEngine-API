using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using TravelEngine.Api.Authentication;
using TravelEngine.Api.Authorization;
using TravelEngine.Api.Contracts;
using TravelEngine.Infrastructure.Identity;
using TravelEngine.Infrastructure.Persistence;

namespace TravelEngine.Api.Services;

public sealed class AuthService(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
    TravelEngineDbContext dbContext,
    JwtTokenService tokenService,
    JwtOptions jwtOptions)
{
    public async Task<Dictionary<string, string[]>?> RegisterAsync(
        RegisterRequest request,
        CancellationToken cancellationToken)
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
            return errors;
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

        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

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
            return null;
        }

        if (result.Succeeded)
        {
            var roleResult = await userManager.AddToRoleAsync(user, ApplicationRoles.User);

            if (!roleResult.Succeeded)
            {
                throw new InvalidOperationException(
                    $"Default role assignment failed: " +
                    $"{string.Join(", ", roleResult.Errors.Select(error => error.Code))}");
            }

            await transaction.CommitAsync(cancellationToken);

            return null;
        }

        var identityErrors = result.Errors.ToArray();

        if (identityErrors.Length > 0 && identityErrors.All(error => error.Code is
            nameof(IdentityErrorDescriber.DuplicateEmail)
            or nameof(IdentityErrorDescriber.DuplicateUserName)))
        {
            return null;
        }

        return identityErrors
            .GroupBy(error => error.Code)
            .ToDictionary(
                group => group.Key,
                group => group.Select(error => error.Description).ToArray());
    }

    public async Task<(LoginResponse? Response, Dictionary<string, string[]>? Errors)> LoginAsync(
        LoginRequest request,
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
            return (null, errors);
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
            return (null, null);
        }

        var result = await signInManager.CheckPasswordSignInAsync(user, password!, lockoutOnFailure: true);

        if (!result.Succeeded
            || await UserRoleLookup.GetSupportedRoleAsync(dbContext, user.Id, cancellationToken) is null)
        {
            await transaction.CommitAsync(CancellationToken.None);

            return (null, null);
        }

        var lifetime = TimeSpan.FromDays(jwtOptions.SessionLifetimeDays);
        var session = new UserSession(user.Id, DateTime.UtcNow, lifetime);
        var accessToken = tokenService.GenerateToken(session);

        dbContext.UserSessions.Add(session);
        await dbContext.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return (new LoginResponse("Bearer", accessToken, (int)lifetime.TotalSeconds), null);
    }

    public async Task LogoutAsync(Guid userId, Guid sessionId, CancellationToken cancellationToken)
    {
        var utcNow = DateTime.UtcNow;

        await dbContext.UserSessions
            .Where(session => session.Id == sessionId
                && session.UserId == userId
                && session.RevokedAtUtc == null)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(
                    session => session.RevokedAtUtc, utcNow), cancellationToken);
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
