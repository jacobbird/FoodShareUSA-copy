using FoodShareUSA.Api.Models;

namespace FoodShareUSA.Api.Services;

public interface IAuthService
{
    Task<(bool Succeeded, string UserId, string Email, string ConfirmationToken, string[] Errors)> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default);

    Task<AuthResponse?> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default);

    Task<AuthResponse?> LoginWithSupabaseAsync(SupabaseAuthExchangeRequest request, CancellationToken cancellationToken = default);

    Task<AuthResponse?> RefreshAsync(string refreshToken, CancellationToken cancellationToken = default);

    Task<bool> LogoutAsync(string refreshToken, CancellationToken cancellationToken = default);

    Task<bool> ConfirmEmailAsync(string userId, string token);

    Task<(bool Succeeded, string Error)> AddRoleAsync(string userId, string role, CancellationToken cancellationToken = default);

    Task<string?> CreatePasswordResetCodeAsync(string email);

    Task<(bool Succeeded, string[] Errors)> ResetPasswordAsync(ResetPasswordRequest request);
}
