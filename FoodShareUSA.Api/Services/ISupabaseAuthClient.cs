using System.Text.Json;
using FoodShareUSA.Api.Models;

namespace FoodShareUSA.Api.Services;

public interface ISupabaseAuthClient
{
    Task<SupabaseUserInfo?> GetUserAsync(string accessToken, CancellationToken cancellationToken = default);
}

public sealed class SupabaseAuthClient(HttpClient httpClient, IConfiguration configuration) : ISupabaseAuthClient
{
    public async Task<SupabaseUserInfo?> GetUserAsync(string accessToken, CancellationToken cancellationToken = default)
    {
        var supabaseUrl = configuration["Supabase:Url"];
        var anonKey = configuration["Supabase:AnonKey"];
        if (!Uri.TryCreate(supabaseUrl, UriKind.Absolute, out var baseUri)
            || baseUri.Scheme != Uri.UriSchemeHttps
            || string.IsNullOrWhiteSpace(anonKey))
        {
            throw new InvalidOperationException("Supabase:Url and Supabase:AnonKey must be configured to enable social sign-in.");
        }

        using var request = new HttpRequestMessage(HttpMethod.Get, new Uri(baseUri, "auth/v1/user"));
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", accessToken);
        request.Headers.Add("apikey", anonKey);
        using var response = await httpClient.SendAsync(request, cancellationToken);
        if (response.StatusCode is System.Net.HttpStatusCode.Unauthorized or System.Net.HttpStatusCode.Forbidden)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();
        using var userDocument = await JsonDocument.ParseAsync(
            await response.Content.ReadAsStreamAsync(cancellationToken), cancellationToken: cancellationToken);
        var root = userDocument.RootElement;
        if (root.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        var id = root.TryGetProperty("id", out var idElement) ? idElement.GetString() : null;
        var email = root.TryGetProperty("email", out var emailElement) ? emailElement.GetString() : null;
        var confirmed = root.TryGetProperty("email_confirmed_at", out var confirmedElement)
            && confirmedElement.ValueKind == JsonValueKind.String
            && !string.IsNullOrWhiteSpace(confirmedElement.GetString());
        var provider = root.TryGetProperty("app_metadata", out var appMetadata)
            && appMetadata.ValueKind == JsonValueKind.Object
            && appMetadata.TryGetProperty("provider", out var providerElement)
                ? providerElement.GetString()?.ToLowerInvariant()
                : null;
        var displayName = root.TryGetProperty("user_metadata", out var metadata)
            && metadata.ValueKind == JsonValueKind.Object
                ? GetDisplayName(metadata)
                : null;

        if (string.IsNullOrWhiteSpace(id)
            || string.IsNullOrWhiteSpace(email)
            || !confirmed
            || provider is not ("google" or "apple"))
        {
            return null;
        }

        return new SupabaseUserInfo(id, email, displayName, provider);
    }

    private static string? GetDisplayName(JsonElement metadata)
    {
        foreach (var key in new[] { "full_name", "name", "display_name" })
        {
            if (metadata.TryGetProperty(key, out var value)
                && value.ValueKind == JsonValueKind.String
                && !string.IsNullOrWhiteSpace(value.GetString()))
            {
                return value.GetString();
            }
        }

        return null;
    }
}
