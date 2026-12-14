using FoodShareUSA.Models;

namespace FoodShareUSA.Tests;

public sealed class OrderTotalsTests
{
    [Fact]
    public void EmptyOrder_HasZeroTotalAndItemCount()
    {
        var order = CreateOrder([]);

        Assert.Equal(0m, order.TotalPrice);
        Assert.Equal(0, order.ItemCount);
    }

    [Fact]
    public void OrderItem_TotalPrice_MultipliesUnitPriceByQuantity()
    {
        var item = CreateItem(unitPrice: 4.25m, quantity: 3);

        Assert.Equal(12.75m, item.TotalPrice);
    }

    [Fact]
    public void Order_TotalPriceAndItemCount_AggregateAllItems()
    {
        var order = CreateOrder(
        [
            CreateItem(unitPrice: 4.25m, quantity: 2),
            CreateItem(unitPrice: 3.50m, quantity: 1),
            CreateItem(unitPrice: 10m, quantity: 3)
        ]);

        Assert.Equal(42m, order.TotalPrice);
        Assert.Equal(6, order.ItemCount);
    }

    private static Order CreateOrder(IReadOnlyList<OrderItem> items) => new(
        Guid.NewGuid(),
        Guid.NewGuid(),
        items,
        "Created",
        DateTimeOffset.UtcNow);

    private static OrderItem CreateItem(decimal unitPrice, int quantity) => new(
        Guid.NewGuid(),
        Guid.NewGuid(),
        Guid.NewGuid(),
        Guid.NewGuid(),
        "Community Kitchen",
        "Meal",
        unitPrice,
        quantity);
}
