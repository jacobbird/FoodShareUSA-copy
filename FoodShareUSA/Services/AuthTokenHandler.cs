using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FoodShareUSA.Models;

namespace FoodShareUSA.Services;

public sealed class AuthTokenHandler(ITokenStore tokenStore) : DelegatingHandler
{
    private const string RetryHeader = "X-FoodShare-Retry";

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var accessToken = await tokenStore.GetAccessTokenAsync();
        if (!string.IsNullOrWhiteSpace(accessToken))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        }

        var response = await base.SendAsync(request, cancellationToken);
        if (response.StatusCode != HttpStatusCode.Unauthorized || request.Headers.Contains(RetryHeader))
        {
            return response;
        }

        var refreshToken = await tokenStore.GetRefreshTokenAsync();
        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            return response;
        }

        var refreshRequest = new HttpRequestMessage(HttpMethod.Post, new Uri(request.RequestUri!, "/api/auth/refresh"))
        {
            Content = JsonContent.Create(new { RefreshToken = refreshToken })
        };

        var refreshResponse = await base.SendAsync(refreshRequest, cancellationToken);
        if (!refreshResponse.IsSuccessStatusCode)
        {
            await tokenStore.ClearAsync();
            return response;
        }

        var auth = await refreshResponse.Content.ReadFromJsonAsync<AuthResponseDto>(cancellationToken);
        if (auth is null)
        {
            await tokenStore.ClearAsync();
            return response;
        }

        await tokenStore.SetTokensAsync(auth.AccessToken, auth.RefreshToken);

        var retry = await CloneAsync(request, cancellationToken);
        retry.Headers.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);
        retry.Headers.TryAddWithoutValidation(RetryHeader, "1");

        response.Dispose();
        return await base.SendAsync(retry, cancellationToken);
    }

    private static async Task<HttpRequestMessage> CloneAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var clone = new HttpRequestMessage(request.Method, request.RequestUri);

        foreach (var header in request.Headers)
        {
            clone.Headers.TryAddWithoutValidation(header.Key, header.Value);
        }

        if (request.Content is not null)
        {
            var bytes = await request.Content.ReadAsByteArrayAsync(cancellationToken);
            clone.Content = new ByteArrayContent(bytes);
            foreach (var header in request.Content.Headers)
            {
                clone.Content.Headers.TryAddWithoutValidation(header.Key, header.Value);
            }
        }

        clone.Version = request.Version;
        clone.VersionPolicy = request.VersionPolicy;
        return clone;
    }
}
