using System.Net;
using System.Text;
using FoodShareUSA.Api.Services;
using Microsoft.Extensions.Configuration;

namespace FoodShareUSA.Tests;

public sealed class SupabaseAuthClientTests
{
    [Fact]
    public async Task GetUserAsync_ValidGoogleSession_ReturnsVerifiedIdentity()
    {
        using var handler = new StubHttpMessageHandler(request =>
        {
            Assert.Equal("Bearer", request.Headers.Authorization?.Scheme);
            Assert.Equal("supabase-public-key", request.Headers.GetValues("apikey").Single());
            Assert.Equal(new Uri("https://example.supabase.co/auth/v1/user"), request.RequestUri);
            return JsonResponse("""
                {
                  "id": "external-user-id",
                  "email": "person@example.com",
                  "email_confirmed_at": "2026-01-01T00:00:00Z",
                  "app_metadata": { "provider": "google" },
                  "user_metadata": { "full_name": "Test Person" }
                }
                """);
        });
        using var httpClient = new HttpClient(handler);
        var client = CreateClient(httpClient);

        var user = await client.GetUserAsync("supabase-access-token");

        Assert.NotNull(user);
        Assert.Equal("external-user-id", user.Id);
        Assert.Equal("person@example.com", user.Email);
        Assert.Equal("Test Person", user.DisplayName);
        Assert.Equal("google", user.Provider);
    }

    [Theory]
    [InlineData("null", HttpStatusCode.OK)]
    [InlineData("{\"id\":\"id\",\"email\":\"person@example.com\",\"app_metadata\":{\"provider\":\"email\"}}", HttpStatusCode.OK)]
    [InlineData("{}", HttpStatusCode.Unauthorized)]
    public async Task GetUserAsync_UnverifiedOrNonSocialSession_IsRejected(string content, HttpStatusCode statusCode)
    {
        using var handler = new StubHttpMessageHandler(_ => new HttpResponseMessage(statusCode)
        {
            Content = new StringContent(content, Encoding.UTF8, "application/json")
        });
        using var httpClient = new HttpClient(handler);
        var client = CreateClient(httpClient);

        var user = await client.GetUserAsync("token");

        Assert.Null(user);
    }

    private static SupabaseAuthClient CreateClient(HttpClient httpClient)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Supabase:Url"] = "https://example.supabase.co",
                ["Supabase:AnonKey"] = "supabase-public-key"
            })
            .Build();
        return new SupabaseAuthClient(httpClient, configuration);
    }

    private static HttpResponseMessage JsonResponse(string content) => new(HttpStatusCode.OK)
    {
        Content = new StringContent(content, Encoding.UTF8, "application/json")
    };

    private sealed class StubHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> responseFactory) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(responseFactory(request));
    }
}
