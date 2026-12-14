namespace FoodShareUSA.Api.Models;

public sealed record ProfileResponse(
    string UserId,
    string Email,
    string? DisplayName,
    string? PhoneNumber,
    string? Address,
    string? Vehicle,
    bool HasAvatar,
    DateTimeOffset? AvatarUpdatedAt,
    string[] Roles);

public sealed record UpdateProfileRequest(
    string? DisplayName,
    string? PhoneNumber,
    string? Address,
    string? Vehicle);
