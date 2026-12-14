namespace FoodShareUSA.Api.Models;

public sealed record RegisterRequest(
    string Email,
    string Password,
    string? DisplayName = null,
    string? Role = null);

public sealed record RegisterResponse(
    string UserId,
    string Email,
    string ConfirmationToken);

public sealed record LoginRequest(string Email, string Password);

public sealed record ForgotPasswordRequest(string Email);

public sealed record AddRoleRequest(string Role);

public sealed record ResetPasswordRequest(string Email, string Code, string NewPassword);

public sealed record RefreshRequest(string RefreshToken);

public sealed record LogoutRequest(string RefreshToken);

public sealed record ConfirmEmailRequest(string UserId, string Token);

public sealed record AuthResponse(
    string AccessToken,
    DateTimeOffset AccessTokenExpiresAt,
    string RefreshToken,
    DateTimeOffset RefreshTokenExpiresAt,
    string Email,
    string[] Roles);
