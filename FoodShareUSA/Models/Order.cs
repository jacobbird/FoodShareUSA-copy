namespace FoodShareUSA.Models;

public sealed record Order(
    Guid Id,
    Guid UserId,
    IReadOnlyList<OrderItem> Items,
    string Status,
    DateTimeOffset CreatedAt,
    DriverAssignment? DriverAssignment = null,
    Address? PickupAddress = null)
{
    public decimal TotalPrice => Items.Sum(item => item.TotalPrice);

    public int ItemCount => Items.Sum(item => item.Quantity);
}

public sealed record DriverAssignment(
    Guid OrderId,
    Guid DriverId,
    DateTimeOffset AssignedAt);
