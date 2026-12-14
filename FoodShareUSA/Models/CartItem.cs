namespace FoodShareUSA.Models;

public sealed record CartItem(
    Guid Id,
    Guid RestaurantId,
    Guid MenuItemId,
    string RestaurantName,
    string Name,
    decimal UnitPrice,
    int Quantity = 1,
    decimal UnitWeight = 40m)
{
    public decimal EffectiveUnitWeight => MenuItem.PoundsPerBox;

    public string DisplayName => string.Equals(Name, "Garden Salad", StringComparison.OrdinalIgnoreCase)
        ? "Bakery"
        : Name;

    public decimal TotalPrice => UnitPrice * Quantity;

    public decimal TotalWeight => EffectiveUnitWeight * Quantity;

    public string WeightLabel => $"40 lbs per box | Total: {TotalWeight:0.##} lbs";

    public string QuantityLabel => string.Equals(Name, "Banana Box", StringComparison.OrdinalIgnoreCase)
        ? $"Boxes: {Quantity}"
        : $"Quantity: {Quantity} units";
}
