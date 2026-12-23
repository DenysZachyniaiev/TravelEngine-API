using System.ComponentModel.DataAnnotations;

namespace TravelEngine.Api.Contracts;

public sealed record UpdateProfileRequest(
    [property: Required] string? DisplayName,
    [property: Required] bool? IsPublic);
