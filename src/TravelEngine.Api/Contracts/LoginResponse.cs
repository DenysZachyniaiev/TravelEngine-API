namespace TravelEngine.Api.Contracts;

public sealed record LoginResponse(string TokenType, string AccessToken, int ExpiresIn);
