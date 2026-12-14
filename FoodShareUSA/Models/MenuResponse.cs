namespace FoodShareUSA.Models;

public sealed record MenuResponse(
    Guid RestaurantId,
    IReadOnlyList<MenuItem> Items);
