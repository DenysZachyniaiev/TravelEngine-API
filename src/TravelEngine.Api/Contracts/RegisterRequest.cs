using System.ComponentModel.DataAnnotations;

namespace TravelEngine.Api.Contracts;

public sealed record RegisterRequest(
    [property: Required] string? Email,
    [property: Required] string? Password,
    [property: Required] string? DisplayName);
