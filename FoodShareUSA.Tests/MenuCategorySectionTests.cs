using FoodShareUSA.Models;

namespace FoodShareUSA.Tests;

public sealed class MenuCategorySectionTests
{
    [Fact]
    public void GardenSaladAppearsInBakeryAndItsOriginalSectionWithSharedQuantity()
    {
        var salad = new MenuItem(Guid.NewGuid(), "Garden Salad", "Fresh greens", 40, 9, true, "Produce");
        var fruit = new MenuItem(Guid.NewGuid(), "Fruit", "Fresh fruit", 2, 5, true, "Produce");
        var bread = new MenuItem(Guid.NewGuid(), "Bread", "Fresh bread", 2, 4, true, "Bakery");

        var sections = MenuCategorySection.CreateSections([salad, fruit, bread]);
        var bakery = Assert.Single(sections, section => section.Name == "Bakery");
        var produce = Assert.Single(sections, section => section.Name == "Produce");

        Assert.Equal("Bakery (2)", bakery.Header);
        Assert.Equal(new[] { bread, salad }, bakery.Items);
        Assert.Equal(new[] { salad, fruit }, produce.Items);
        Assert.Same(produce.Items[0], bakery.Items[1]);

        bakery.Items[1].CartQuantity = 3;
        Assert.Equal(3, produce.Items[0].CartQuantity);
        Assert.Equal("Units: Box | 40 lbs per box | Total: 120 lbs", produce.Items[0].WeightSummary);
    }

    [Fact]
    public void GardenSaladAppearsOnceInEveryCategoryWithSharedCartState()
    {
        var salad = new MenuItem(Guid.NewGuid(), "Garden Salad", "Fresh greens", 40, 9, true, "Produce");
        var toy = new MenuItem(Guid.NewGuid(), "Toy", "A toy", 2, 5, true, "Toys");

        var sections = MenuCategorySection.CreateSections([salad, toy]);

        Assert.Equal(new[] { "Bakery", "Drinks", "Dairy", "Meat", "Mixed", "Deli", "Produce", "Non-Food", "Toys" },
            sections.Select(section => section.Name));
        foreach (var section in sections)
        {
            Assert.Same(salad, Assert.Single(section.Items, item => item.Name == "Garden Salad"));
            Assert.Equal($"{section.Name} ({section.Items.Count})", section.Header);
        }
        Assert.Contains(toy, sections.Single(section => section.Name == "Toys").Items);

        sections.Single(section => section.Name == "Dairy").Items.Single().CartQuantity = 4;
        Assert.All(sections, section => Assert.Equal(4, section.Items.Single(item => item.Name == "Garden Salad").CartQuantity));
    }

    [Fact]
    public void GardenSaladAlreadyInBakeryIsNotDuplicated()
    {
        var salad = new MenuItem(Guid.NewGuid(), "garden salad", "Fresh greens", 1, 9, true, " bakery ");

        var sections = MenuCategorySection.CreateSections([salad]);
        var bakery = Assert.Single(sections, section => section.Name == "Bakery");

        Assert.True(salad.IsGardenSalad);
        Assert.Same(salad, Assert.Single(bakery.Items));
        Assert.Equal("Bakery (1)", bakery.Header);
        Assert.All(sections, section => Assert.Same(salad, Assert.Single(section.Items)));
    }

    [Fact]
    public void BakeryRemainsEmptyWhenThereIsNoBakeryItem()
    {
        var fruit = new MenuItem(Guid.NewGuid(), "Fruit", "Fresh fruit", 2, 5, true, "Produce");

        var sections = MenuCategorySection.CreateSections([fruit]);
        var bakery = Assert.Single(sections, section => section.Name == "Bakery");

        Assert.Empty(bakery.Items);
        Assert.Equal("Bakery (0)", bakery.Header);
    }

    [Fact]
    public void HeaderUpdatesWhenItemsChange()
    {
        var section = new MenuCategorySection("Bakery");
        var changes = new List<string?>();
        section.PropertyChanged += (_, args) => changes.Add(args.PropertyName);
        var item = new MenuItem(Guid.NewGuid(), "Bread", "Fresh bread", 2, 4, true, "Bakery");

        Assert.Equal("Bakery (0)", section.Header);
        section.Items.Add(item);
        Assert.Equal("Bakery (1)", section.Header);
        Assert.Contains(nameof(MenuCategorySection.Header), changes);

        changes.Clear();
        section.Items.Remove(item);
        Assert.Equal("Bakery (0)", section.Header);
        Assert.Contains(nameof(MenuCategorySection.Header), changes);
    }
}
