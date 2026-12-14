namespace FoodShareUSA.Services;

public interface ITokenStore
{
    Task<string?> GetAccessTokenAsync();

    Task<string?> GetRefreshTokenAsync();

    Task SetTokensAsync(string accessToken, string refreshToken);

    Task ClearAsync();
}
