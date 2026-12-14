using FoodShareUSA.Models;

namespace FoodShareUSA.Tests;

public sealed class MenuCategoryImageTests
{
    [Theory]
    [InlineData("Bakery", "bread.jpg")]
    [InlineData("Beverage", "soda.jpg")]
    [InlineData("Beverages", "soda.jpg")]
    [InlineData("Drinks", "soda.jpg")]
    [InlineData("Dairy", "dairy.jpg")]
    [InlineData("Meat", "meat.jpg")]
    [InlineData("Mixed", "frozen.jpg")]
    [InlineData("Mix (dry-frozen)", "frozen.jpg")]
    [InlineData("Mix (dry+frozed)", "frozen.jpg")]
    [InlineData(" Mix (dry + frozen) ", "frozen.jpg")]
    [InlineData("Prepared/Deli", "deli.jpg")]
    [InlineData("Deli", "deli.jpg")]
    [InlineData(" produce ", "produce_2.jpg")]
    [InlineData("Toys", "toys.jpg")]
    [InlineData("Non-Food", "toys.jpg")]
    [InlineData("Other", null)]
    public void CategoryHeadingAndItemsUseTheSamePhoto(string category, string? expectedImage)
    {
        var section = new MenuCategorySection(MenuCategorySection.NormalizeCategory(category));
        var item = new MenuItem(Guid.NewGuid(), "Item", "Description", 1, 1, true, category);

        Assert.Equal(expectedImage, section.Image);
        Assert.Equal(expectedImage, item.CategoryImage);
    }
}
