using Microsoft.AspNetCore.Identity;

namespace TravelEngine.Infrastructure.Identity;

public sealed class ApplicationUser : IdentityUser<Guid>
{
    public string DisplayName { get; set; } = string.Empty;
    public bool IsPublic { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}
