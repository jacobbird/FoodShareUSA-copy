using FoodShareUSA.Api.Hubs;
using FoodShareUSA.Api.Models;
using Microsoft.AspNetCore.SignalR;

namespace FoodShareUSA.Api.Services;

public interface IOrderEventsService
{
    Task BroadcastOrderStatusAsync(Order order, CancellationToken cancellationToken = default);

    Task BroadcastDriverLocationAsync(
        Guid driverId,
        Guid orderId,
        double latitude,
        double longitude,
        CancellationToken cancellationToken = default);

    Task BroadcastDriverOfferAsync(Guid driverId, Order order, CancellationToken cancellationToken = default);
}

public sealed class OrderEventsService(IHubContext<OrderHub> hubContext) : IOrderEventsService
{
    public Task BroadcastDriverOfferAsync(Guid driverId, Order order, CancellationToken cancellationToken = default)
    {
        var group = OrderHub.GetDriverGroupName(driverId);
        return hubContext.Clients.Group(group).SendAsync("DriverOrderOffered", order, cancellationToken);
    }

    public async Task BroadcastOrderStatusAsync(Order order, CancellationToken cancellationToken = default)
    {
        var payload = new OrderStatusChangedEvent(
            order.Id,
            order.UserId,
            order.DriverAssignment?.DriverId,
            order.Status,
            DateTimeOffset.UtcNow);

        var orderGroup = OrderHub.GetOrderGroupName(order.Id);
        await hubContext.Clients.Group(orderGroup)
            .SendAsync(OrderHub.OrderStatusChangedMethod, payload, cancellationToken);

        if (order.DriverAssignment?.DriverId is Guid driverId)
        {
            var driverGroup = OrderHub.GetDriverGroupName(driverId);
            await hubContext.Clients.Group(driverGroup)
                .SendAsync(OrderHub.OrderStatusChangedMethod, payload, cancellationToken);
        }
    }

    public async Task BroadcastDriverLocationAsync(
        Guid driverId,
        Guid orderId,
        double latitude,
        double longitude,
        CancellationToken cancellationToken = default)
    {
        var payload = new DriverLocationUpdatedEvent(
            driverId,
            orderId,
            latitude,
            longitude,
            DateTimeOffset.UtcNow);

        var driverGroup = OrderHub.GetDriverGroupName(driverId);
        await hubContext.Clients.Group(driverGroup)
            .SendAsync(OrderHub.DriverLocationUpdatedMethod, payload, cancellationToken);

        var orderGroup = OrderHub.GetOrderGroupName(orderId);
        await hubContext.Clients.Group(orderGroup)
            .SendAsync(OrderHub.DriverLocationUpdatedMethod, payload, cancellationToken);
    }
}
