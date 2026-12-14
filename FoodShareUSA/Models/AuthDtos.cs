namespace FoodShareUSA.Models;

public sealed record RegisterRequestDto(
    string Email,
    string Password,
    string? DisplayName = null,
    string? Role = null);

public sealed record RegisterResponseDto(
    string UserId,
    string Email,
    string ConfirmationToken);

public sealed record LoginRequestDto(string Email, string Password);

public sealed record AuthResponseDto(
    string AccessToken,
    DateTimeOffset AccessTokenExpiresAt,
    string RefreshToken,
    DateTimeOffset RefreshTokenExpiresAt,
    string Email,
    string[] Roles);
