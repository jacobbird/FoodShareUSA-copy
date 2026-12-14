using System.Net;
using System.Net.Http.Json;
using FoodShareUSA.Models;

namespace FoodShareUSA.Services;

public sealed class HttpGleanerQueueService(HttpClient httpClient) : IGleanerQueueService
{
    public async Task<GleanerQueueStatus?> GetStatusAsync(Guid orderId, CancellationToken cancellationToken = default)
    {
        using HttpResponseMessage response = await httpClient.GetAsync($"api/orders/{orderId:D}/gleaner-queue", cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<GleanerQueueStatus>(cancellationToken: cancellationToken);
    }
}
