using Microsoft.AspNetCore.Identity;
using TravelEngine.Infrastructure.Identity;
using TravelEngine.Infrastructure.Persistence;

namespace TravelEngine.Api.Authentication;

internal static class DevelopmentUserSeeder
{
    public static async Task SeedAsync(IServiceProvider services, string password)
    {
        if (string.IsNullOrWhiteSpace(password) || password.Length is < 12 or > 128)
        {
            throw new InvalidOperationException("Invalid development user password.");
        }

        await using var scope = services.CreateAsyncScope();

        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var dbContext = scope.ServiceProvider.GetRequiredService<TravelEngineDbContext>();

        await SeedAccountAsync(userManager, dbContext, "user@example.com",
            "Test User", password, ApplicationRoles.User);

        await SeedAccountAsync(userManager, dbContext, "admin@example.com",
            "Administrator", password, ApplicationRoles.Admin);
    }

    private static async Task SeedAccountAsync(
        UserManager<ApplicationUser> userManager,
        TravelEngineDbContext dbContext,
        string email,
        string displayName,
        string password,
        string role)
    {
        var existingUser = await userManager.FindByEmailAsync(email);

        if (existingUser is not null)
        {
            var existingRoles = await userManager.GetRolesAsync(existingUser);

            if (existingRoles.Count != 1 || !existingRoles.Contains(role))
            {
                throw new InvalidOperationException(
                    $"Development account '{email}' must have exactly the '{role}' role.");
            }

            return;
        }

        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            Email = email,
            UserName = email,
            DisplayName = displayName,
            IsPublic = false,
            CreatedAtUtc = DateTime.UtcNow
        };

        await using var transaction = await dbContext.Database.BeginTransactionAsync();

        var result = await userManager.CreateAsync(user, password);

        if (!result.Succeeded)
        {
            throw new InvalidOperationException(
                $"Development user creation failed: " +
                $"{string.Join(", ", result.Errors.Select(error => error.Code))}");
        }

        var roleResult = await userManager.AddToRoleAsync(user, role);

        if (!roleResult.Succeeded)
        {
            throw new InvalidOperationException(
                $"Development user role assignment failed: " +
                $"{string.Join(", ", roleResult.Errors.Select(error => error.Code))}");
        }

        await transaction.CommitAsync();
    }
}
