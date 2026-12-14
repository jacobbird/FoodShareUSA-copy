namespace FoodShareUSA.Models;

public sealed record OrderItem(
    Guid Id,
    Guid OrderId,
    Guid RestaurantId,
    Guid MenuItemId,
    string RestaurantName,
    string Name,
    decimal UnitPrice,
    int Quantity = 1)
{
    public decimal TotalPrice => UnitPrice * Quantity;
}
