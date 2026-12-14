using FoodShareUSA.Models;

namespace FoodShareUSA.Services;

public interface IAuthClientService
{
    Task<AuthResponseDto?> LoginAsync(string email, string password, CancellationToken cancellationToken = default);

    Task<AuthResponseDto?> LoginWithProviderAsync(string provider, string? role = null, CancellationToken cancellationToken = default);

    Task<RegisterResponseDto?> RegisterAsync(string email, string password, string? displayName = null, string? role = null, CancellationToken cancellationToken = default);

    Task<AuthResponseDto?> RefreshAsync(CancellationToken cancellationToken = default);

    Task LogoutAsync(CancellationToken cancellationToken = default);

    Task<AuthResponseDto?> AddRoleAsync(string role, CancellationToken cancellationToken = default);

    Task<string?> RequestPasswordResetAsync(string email, CancellationToken cancellationToken = default);

    Task ResetPasswordAsync(string email, string code, string newPassword, CancellationToken cancellationToken = default);
}
