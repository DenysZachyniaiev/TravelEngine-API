using Microsoft.AspNetCore.Identity;
using TravelEngine.Infrastructure.Identity;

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

        var userManager = scope.ServiceProvider
            .GetRequiredService<UserManager<ApplicationUser>>();

        const string email = "dev@example.com";

        if (await userManager.FindByEmailAsync(email) is not null)
        {
            return;
        }

        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            UserName = email,
            Email = email,
            DisplayName = "Developer",
            IsPublic = false,
            CreatedAtUtc = DateTime.UtcNow
        };

        var result = await userManager.CreateAsync(user, password);

        if (!result.Succeeded)
        {
            throw new InvalidOperationException(
                $"Development user creation failed: {string.Join(", ", result.Errors.Select(error => error.Code))}");
        }
    }
}
