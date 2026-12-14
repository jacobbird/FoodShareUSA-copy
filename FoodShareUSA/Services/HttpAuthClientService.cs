using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using FoodShareUSA.Models;
using Microsoft.Maui.Authentication;
using Microsoft.Extensions.Configuration;

namespace FoodShareUSA.Services;

public sealed class HttpAuthClientService(
    HttpClient httpClient,
    ITokenStore tokenStore,
    IHttpClientFactory httpClientFactory,
    IConfiguration configuration) : IAuthClientService
{
    public async Task<AuthResponseDto?> LoginAsync(string email, string password, CancellationToken cancellationToken = default)
    {
        using var response = await httpClient.PostAsJsonAsync(
            "api/auth/login",
            new LoginRequestDto(email, password),
            cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        var auth = await response.Content.ReadFromJsonAsync<AuthResponseDto>(cancellationToken);
        if (auth is null)
        {
            return null;
        }

        await tokenStore.SetTokensAsync(auth.AccessToken, auth.RefreshToken);
        return auth;
    }

    public async Task<AuthResponseDto?> LoginWithProviderAsync(
        string provider,
        string? role = null,
        CancellationToken cancellationToken = default)
    {
        if (OperatingSystem.IsWindows())
        {
            throw new NotSupportedException("Google and Apple sign-in are supported on Android, iOS, and Mac Catalyst. MAUI WebAuthenticator is not supported on Windows.");
        }

        var providerName = provider.Trim().ToLowerInvariant();
        if (providerName is not ("google" or "apple"))
        {
            throw new ArgumentOutOfRangeException(nameof(provider), "Only Google and Apple sign-in are supported.");
        }

        var supabase = ExternalAuthConfiguration.From(configuration);
        var verifier = CreateCodeVerifier();
        var challenge = CreateCodeChallenge(verifier);
        var callbackUri = new Uri("foodshareusa://auth-callback");
        var authorizeUri = BuildAuthorizeUri(supabase, providerName, callbackUri, challenge);
        var browserResult = await WebAuthenticator.Default.AuthenticateAsync(
            new WebAuthenticatorOptions
            {
                Url = authorizeUri,
                CallbackUrl = callbackUri,
                PrefersEphemeralWebBrowserSession = true
            }, cancellationToken);

        if (browserResult.Properties.TryGetValue("error", out var authError))
        {
            throw new InvalidOperationException($"{providerName} sign-in failed: {authError}");
        }

        if (!browserResult.Properties.TryGetValue("code", out var authCode) || string.IsNullOrWhiteSpace(authCode))
        {
            throw new InvalidOperationException("The identity provider did not return an authorization code.");
        }

        var supabaseClient = httpClientFactory.CreateClient();
        using var tokenRequest = new HttpRequestMessage(HttpMethod.Post, new Uri(new Uri(supabase.SupabaseUrl + "/"), "auth/v1/token?grant_type=pkce"))
        {
            Content = JsonContent.Create(new { auth_code = authCode, code_verifier = verifier })
        };
        tokenRequest.Headers.Add("apikey", supabase.SupabaseAnonKey);
        using var tokenResponse = await supabaseClient.SendAsync(tokenRequest, cancellationToken);
        if (!tokenResponse.IsSuccessStatusCode)
        {
            throw new InvalidOperationException("Supabase could not exchange the sign-in code. Check the provider configuration and redirect URL allow list.");
        }

        using var tokenDocument = await JsonDocument.ParseAsync(
            await tokenResponse.Content.ReadAsStreamAsync(cancellationToken), cancellationToken: cancellationToken);
        if (!tokenDocument.RootElement.TryGetProperty("access_token", out var accessTokenElement)
            || string.IsNullOrWhiteSpace(accessTokenElement.GetString()))
        {
            throw new InvalidOperationException("Supabase did not return an access token.");
        }

        using var apiResponse = await httpClient.PostAsJsonAsync(
            "api/auth/supabase",
            new SupabaseAuthExchangeRequest(accessTokenElement.GetString()!, role),
            cancellationToken);
        if (!apiResponse.IsSuccessStatusCode)
        {
            throw new InvalidOperationException(apiResponse.StatusCode == System.Net.HttpStatusCode.ServiceUnavailable
                ? "The API's Supabase Auth configuration is incomplete. Contact the administrator."
                : "The API could not validate this social sign-in. Ensure the provider returns a verified email.");
        }

        var auth = await apiResponse.Content.ReadFromJsonAsync<AuthResponseDto>(cancellationToken);
        if (auth is null)
        {
            throw new InvalidOperationException("The API returned an invalid sign-in response.");
        }

        await tokenStore.SetTokensAsync(auth.AccessToken, auth.RefreshToken);
        return auth;
    }

    private static Uri BuildAuthorizeUri(
        ExternalAuthConfiguration supabase,
        string provider,
        Uri callbackUri,
        string challenge)
    {
        var query = string.Join("&", new Dictionary<string, string>
        {
            ["provider"] = provider,
            ["redirect_to"] = callbackUri.AbsoluteUri,
            ["code_challenge"] = challenge,
            ["code_challenge_method"] = "s256"
        }.Select(pair => $"{Uri.EscapeDataString(pair.Key)}={Uri.EscapeDataString(pair.Value)}"));
        return new Uri($"{supabase.SupabaseUrl}/auth/v1/authorize?{query}");
    }

    private static string CreateCodeVerifier() => Base64UrlEncode(RandomNumberGenerator.GetBytes(32));

    private static string CreateCodeChallenge(string verifier) =>
        Base64UrlEncode(SHA256.HashData(System.Text.Encoding.ASCII.GetBytes(verifier)));

    private static string Base64UrlEncode(byte[] value) =>
        Convert.ToBase64String(value).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    public async Task<RegisterResponseDto?> RegisterAsync(
        string email,
        string password,
        string? displayName = null,
        string? role = null,
        CancellationToken cancellationToken = default)
    {
        using var response = await httpClient.PostAsJsonAsync(
            "api/auth/register",
            new RegisterRequestDto(email, password, displayName, role),
            cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException(await ReadRegistrationErrorAsync(response, cancellationToken));
        }

        return await response.Content.ReadFromJsonAsync<RegisterResponseDto>(cancellationToken);
    }

    private static async Task<string> ReadRegistrationErrorAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        try
        {
            using var document = await System.Text.Json.JsonDocument.ParseAsync(
                await response.Content.ReadAsStreamAsync(cancellationToken),
                cancellationToken: cancellationToken);
            if (document.RootElement.TryGetProperty("errors", out var errors)
                && errors.ValueKind == System.Text.Json.JsonValueKind.Array)
            {
                var messages = errors.EnumerateArray().Select(error => error.GetString()).Where(text => !string.IsNullOrWhiteSpace(text));
                var joined = string.Join(" ", messages);
                if (joined.Length > 0)
                {
                    return joined;
                }
            }
        }
        catch (System.Text.Json.JsonException)
        {
        }

        return "Registration failed.";
    }

    public async Task<AuthResponseDto?> AddRoleAsync(string role, CancellationToken cancellationToken = default)
    {
        var accessToken = await tokenStore.GetAccessTokenAsync();
        using var request = new HttpRequestMessage(HttpMethod.Post, "api/auth/roles") { Content = JsonContent.Create(new { Role = role }) };
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", accessToken);
        using var response = await httpClient.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException(await ReadRegistrationErrorAsync(response, cancellationToken));
        }

        // The roles live in the access token, so sign in again with the refresh token to pick up the new one.
        return await RefreshAsync(cancellationToken);
    }

    public async Task<string?> RequestPasswordResetAsync(string email, CancellationToken cancellationToken = default)
    {
        using var response = await httpClient.PostAsJsonAsync("api/auth/forgot-password", new { Email = email }, cancellationToken);
        response.EnsureSuccessStatusCode();
        using var document = await System.Text.Json.JsonDocument.ParseAsync(
            await response.Content.ReadAsStreamAsync(cancellationToken),
            cancellationToken: cancellationToken);
        return document.RootElement.TryGetProperty("resetCode", out var code) && code.ValueKind == System.Text.Json.JsonValueKind.String
            ? code.GetString()
            : null;
    }

    public async Task ResetPasswordAsync(string email, string code, string newPassword, CancellationToken cancellationToken = default)
    {
        using var response = await httpClient.PostAsJsonAsync(
            "api/auth/reset-password",
            new { Email = email, Code = code, NewPassword = newPassword },
            cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            var error = await ReadRegistrationErrorAsync(response, cancellationToken);
            throw new InvalidOperationException(error == "Registration failed." ? "Password reset failed." : error);
        }
    }

    public async Task LogoutAsync(CancellationToken cancellationToken = default)
    {
        var refreshToken = await tokenStore.GetRefreshTokenAsync();
        try
        {
            if (!string.IsNullOrWhiteSpace(refreshToken))
            {
                using var response = await httpClient.PostAsJsonAsync(
                    "api/auth/logout",
                    new { RefreshToken = refreshToken },
                    cancellationToken);
                response.EnsureSuccessStatusCode();
            }
        }
        finally
        {
            await tokenStore.ClearAsync();
        }
    }

    public async Task<AuthResponseDto?> RefreshAsync(CancellationToken cancellationToken = default)
    {
        var refreshToken = await tokenStore.GetRefreshTokenAsync();
        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            return null;
        }

        using var response = await httpClient.PostAsJsonAsync(
            "api/auth/refresh",
            new { RefreshToken = refreshToken },
            cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            await tokenStore.ClearAsync();
            return null;
        }

        var auth = await response.Content.ReadFromJsonAsync<AuthResponseDto>(cancellationToken);
        if (auth is null)
        {
            await tokenStore.ClearAsync();
            return null;
        }

        await tokenStore.SetTokensAsync(auth.AccessToken, auth.RefreshToken);
        return auth;
    }
}
