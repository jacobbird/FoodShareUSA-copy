using System.Net.Http.Json;
using FoodShareUSA.Models;

namespace FoodShareUSA.Services;

public sealed class HttpOrderWorkflowClient(HttpClient httpClient) : IOrderWorkflowClient
{
    public async Task<DriverQueueDto> GetDriverQueueAsync(CancellationToken cancellationToken = default) =>
        await httpClient.GetFromJsonAsync<DriverQueueDto>("api/orders/driver/queue", cancellationToken)
        ?? new DriverQueueDto([], []);

    public async Task<IReadOnlyList<OrderWorkflowDto>> GetRestaurantQueueAsync(
        CancellationToken cancellationToken = default,
        DateTimeOffset? from = null,
        DateTimeOffset? to = null)
    {
        var url = from is null || to is null
            ? "api/orders/restaurant/queue"
            : $"api/orders/restaurant/queue?from={Uri.EscapeDataString(from.Value.ToString("o"))}&to={Uri.EscapeDataString(to.Value.ToString("o"))}";
        return await httpClient.GetFromJsonAsync<OrderWorkflowDto[]>(url, cancellationToken) ?? [];
    }

    public async Task<IReadOnlyList<OrderWorkflowDto>> GetOpenRequestsAsync(CancellationToken cancellationToken = default) =>
        await httpClient.GetFromJsonAsync<OrderWorkflowDto[]>("api/orders/driver/open", cancellationToken) ?? [];

    public async Task AcceptRequestAsync(Guid orderId, CancellationToken cancellationToken = default)
    {
        using var response = await httpClient.PostAsync($"api/orders/{orderId:D}/gleaner-accept", null, cancellationToken);
        response.EnsureSuccessStatusCode();
    }

    public async Task RespondToDriverOfferAsync(Guid orderId, bool accept, CancellationToken cancellationToken = default)
    {
        using var response = await httpClient.PostAsJsonAsync(
            $"api/orders/{orderId:D}/driver-response",
            new DriverOfferResponseDto(accept),
            cancellationToken);
        response.EnsureSuccessStatusCode();
    }

    public async Task UpdateRestaurantOrderStatusAsync(Guid orderId, string status, CancellationToken cancellationToken = default)
    {
        using var response = await httpClient.PutAsJsonAsync(
            $"api/orders/{orderId:D}/status",
            new { Status = status },
            cancellationToken);
        response.EnsureSuccessStatusCode();
    }

    public async Task CheckInDriverAsync(double latitude, double longitude, CancellationToken cancellationToken = default)
    {
        using var response = await httpClient.PutAsJsonAsync(
            "api/drivers/availability",
            new DriverCheckInDto(latitude, longitude),
            cancellationToken);
        response.EnsureSuccessStatusCode();
    }

    public async Task OpenRouteAsync(OrderWorkflowDto order)
    {
        var address = order.PickupAddress;
        var destination = order.PickupLatitude is double latitude && order.PickupLongitude is double longitude
            ? $"{latitude.ToString(System.Globalization.CultureInfo.InvariantCulture)},{longitude.ToString(System.Globalization.CultureInfo.InvariantCulture)}"
            : Uri.EscapeDataString(address is null ? string.Empty : $"{address.Street}, {address.City}, {address.State} {address.PostalCode}");
        if (string.IsNullOrWhiteSpace(destination))
        {
            return;
        }

        await Launcher.Default.OpenAsync(new Uri($"https://www.google.com/maps/dir/?api=1&destination={destination}"));
    }
}
