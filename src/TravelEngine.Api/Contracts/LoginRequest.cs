using System.ComponentModel.DataAnnotations;

namespace TravelEngine.Api.Contracts;

public sealed record LoginRequest([property: Required] string? Email, [property: Required] string? Password);
