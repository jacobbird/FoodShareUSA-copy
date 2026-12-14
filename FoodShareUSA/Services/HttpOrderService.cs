using System.Net.Http.Json;
using System.Net;
using System.Text.Json;
using FoodShareUSA.Models;

namespace FoodShareUSA.Services;

public sealed class HttpOrderService(HttpClient httpClient) : IOrderService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<Order> CreateOrderAsync(
        Order order,
        CancellationToken cancellationToken = default)
    {
        const int maxAttempts = 3;

        for (var attempt = 1; attempt <= maxAttempts; attempt++)
        {
            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Post, "api/orders")
                {
                    Content = JsonContent.Create(order, options: JsonOptions)
                };
                request.Headers.TryAddWithoutValidation("Idempotency-Key", order.Id.ToString("D"));

                using HttpResponseMessage response = await httpClient.SendAsync(request, cancellationToken);
                if (!IsTransient(response.StatusCode) || attempt == maxAttempts)
                {
                    if (!response.IsSuccessStatusCode)
                    {
                        var body = await response.Content.ReadAsStringAsync(cancellationToken);
                        throw new HttpRequestException($"{(int)response.StatusCode} {body}", null, response.StatusCode);
                    }

                    return await response.Content.ReadFromJsonAsync<Order>(JsonOptions, cancellationToken)
                        ?? throw new InvalidOperationException("The order API returned an empty response.");
                }
            }
            catch (HttpRequestException) when (attempt < maxAttempts)
            {
            }
            catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested && attempt < maxAttempts)
            {
            }

            await Task.Delay(TimeSpan.FromMilliseconds(250 * Math.Pow(2, attempt - 1)), cancellationToken);
        }

        throw new InvalidOperationException("The order request could not be completed.");
    }

    private static bool IsTransient(HttpStatusCode statusCode)
    {
        return statusCode is HttpStatusCode.RequestTimeout
            or HttpStatusCode.TooManyRequests
            || (int)statusCode >= 500;
    }
}
