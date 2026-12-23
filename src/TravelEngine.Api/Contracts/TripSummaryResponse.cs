namespace TravelEngine.Api.Contracts;

public sealed record TripSummaryResponse(
    Guid Id,
    string Name,
    string? Description,
    DateOnly StartDate,
    DateOnly EndDate);
