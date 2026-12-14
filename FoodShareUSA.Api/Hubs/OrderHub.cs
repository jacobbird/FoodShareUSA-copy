using Microsoft.AspNetCore.SignalR;

namespace FoodShareUSA.Api.Hubs;

public sealed class OrderHub : Hub
{
    public const string OrderStatusChangedMethod = "OrderStatusChanged";
    public const string DriverLocationUpdatedMethod = "DriverLocationUpdated";

    public static string GetOrderGroupName(Guid orderId) => $"order-{orderId:N}";

    public static string GetDriverGroupName(Guid driverId) => $"driver-{driverId:N}";

    public Task JoinOrderGroup(Guid orderId)
        => Groups.AddToGroupAsync(Context.ConnectionId, GetOrderGroupName(orderId));

    public Task LeaveOrderGroup(Guid orderId)
        => Groups.RemoveFromGroupAsync(Context.ConnectionId, GetOrderGroupName(orderId));

    public Task JoinDriverGroup(Guid driverId)
        => Groups.AddToGroupAsync(Context.ConnectionId, GetDriverGroupName(driverId));

    public Task LeaveDriverGroup(Guid driverId)
        => Groups.RemoveFromGroupAsync(Context.ConnectionId, GetDriverGroupName(driverId));
}
