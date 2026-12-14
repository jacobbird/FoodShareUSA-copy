namespace FoodShareUSA.Models;

public sealed record OrderWorkflowItem(
    Guid Id,
    Guid OrderId,
    Guid RestaurantId,
    Guid MenuItemId,
    string RestaurantName,
    string Name,
    decimal UnitPrice,
    int Quantity);

public sealed record OrderWorkflowAddress(string Street, string City, string State, string PostalCode, string? Country = null);

public sealed record OrderWorkflowAssignment(Guid OrderId, Guid DriverId, DateTimeOffset AssignedAt);

public sealed record OrderWorkflowDto(
    Guid Id,
    Guid UserId,
    IReadOnlyList<OrderWorkflowItem> Items,
    string Status,
    DateTimeOffset CreatedAt,
    decimal TotalPrice,
    OrderWorkflowAddress? PickupAddress,
    string PaymentStatus,
    OrderWorkflowAssignment? DriverAssignment,
    double? PickupLatitude,
    double? PickupLongitude);

public sealed record DriverCheckInDto(double Latitude, double Longitude);

public sealed record DriverOfferResponseDto(bool Accept);

public sealed record DriverQueueDto(IReadOnlyList<OrderWorkflowDto> Offers, IReadOnlyList<OrderWorkflowDto> ActiveOrders);
