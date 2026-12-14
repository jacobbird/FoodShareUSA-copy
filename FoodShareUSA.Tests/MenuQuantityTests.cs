using FoodShareUSA.Models;

namespace FoodShareUSA.Tests;

public sealed class MenuQuantityTests
{
    [Fact]
    public void BananaBoxUsesBoxControlsAndFortyPoundsPerBox()
    {
        var item = new MenuItem(Guid.NewGuid(), "Banana Box", "Bananas", 10, 5, true, "Produce");

        Assert.True(item.ShowQuantityControls);
        Assert.False(item.ShowAddToCartButton);
        Assert.Equal("Boxes", item.QuantityUnitLabel);
        Assert.Equal(40m, item.UnitWeight);

        item.CartQuantity = 2;

        Assert.Equal(80m, item.TotalWeight);
        Assert.Equal("x2 Banana Box | Weight Each: 40 lbs", item.DisplayName);
        Assert.True(item.ShowWeightSummary);
        Assert.Equal("Units: Box | 40 lbs per box | Total: 80 lbs", item.WeightSummary);
        Assert.Equal("Boxes: 2", item.CartQuantityLabel);
    }

    [Theory]
    [InlineData("Bakery")]
    [InlineData("Beverage")]
    [InlineData("Dairy")]
    [InlineData("Meat")]
    [InlineData("Mix (dry-frozen)")]
    [InlineData("Prepared/Deli")]
    [InlineData("Produce")]
    [InlineData("Non-Food")]
    [InlineData("Other")]
    public void QuantityStateUpdatesForEveryCategory(string category)
    {
        var item = new MenuItem(Guid.NewGuid(), "Item", "Description", 2, 1, true, category);
        var changes = new List<string?>();
        item.PropertyChanged += (_, args) => changes.Add(args.PropertyName);

        Assert.False(item.CanDecreaseQuantity);
        item.CartQuantity = 3;
        Assert.True(item.CanDecreaseQuantity);
        Assert.Equal(120m, item.TotalWeight);
        Assert.Contains(nameof(MenuItem.CanDecreaseQuantity), changes);
        Assert.Contains(nameof(MenuItem.WeightSummary), changes);

        changes.Clear();
        item.CartQuantity = 0;
        Assert.False(item.CanDecreaseQuantity);
        Assert.Equal(0m, item.TotalWeight);
        Assert.Contains(nameof(MenuItem.CanDecreaseQuantity), changes);
    }
}
