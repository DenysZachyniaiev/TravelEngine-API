namespace TravelEngine.Api.Contracts;

public sealed record OwnProfileResponse(
    Guid Id,
    string Email,
    string DisplayName,
    bool IsPublic,
    DateTime CreatedAtUtc);
