using FoodShareUSA.Models;

namespace FoodShareUSA.Tests;

public sealed class CartItemTests
{
    [Fact]
    public void GardenSaladDisplaysAsBakeryInCart()
    {
        var item = new CartItem(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "Restaurant", "Garden Salad", 9m, UnitWeight: 40m);

        Assert.Equal("Bakery", item.DisplayName);
        Assert.Equal(40m, item.EffectiveUnitWeight);
        Assert.Equal("Garden Salad", item.Name);
    }

    [Fact]
    public void OtherItemsKeepTheirOriginalCartDisplayName()
    {
        var item = new CartItem(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "Restaurant", "Apple", 2m);

        Assert.Equal("Apple", item.DisplayName);
    }
}
