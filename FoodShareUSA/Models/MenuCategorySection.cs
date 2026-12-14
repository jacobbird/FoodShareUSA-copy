using System.Collections.ObjectModel;
using System.ComponentModel;

namespace FoodShareUSA.Models;

public sealed class MenuCategorySection : INotifyPropertyChanged
{
    private static readonly string[] MenuCategories =
    [
        "Bakery", "Drinks", "Dairy", "Meat", "Mixed", "Deli", "Produce", "Non-Food"
    ];

    public MenuCategorySection(string name)
    {
        Name = name;
        Items.CollectionChanged += (_, _) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Header)));
    }

    public string Name { get; }

    public ObservableCollection<MenuItem> Items { get; } = [];

    public string Header => $"{Name} ({Items.Count})";

    public double HeaderFontSize => string.Equals(Name, "Bakery", StringComparison.OrdinalIgnoreCase) ? 12 : 20;

    public string? Image => GetCategoryImage(Name);

    public static IReadOnlyList<MenuCategorySection> CreateSections(IReadOnlyList<MenuItem> menu)
    {
        var groups = menu.GroupBy(item => NormalizeCategory(item.Category), StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.ToList(), StringComparer.OrdinalIgnoreCase);
        var salads = menu.Where(item => item.IsGardenSalad).ToList();
        var sections = new List<MenuCategorySection>();

        foreach (var category in MenuCategories.Concat(groups.Keys.Where(key => !MenuCategories.Contains(key, StringComparer.OrdinalIgnoreCase))))
        {
            var section = new MenuCategorySection(category);
            if (groups.TryGetValue(category, out var items))
            {
                foreach (var item in items)
                {
                    section.Items.Add(item);
                }
            }

            foreach (var salad in salads.Where(item =>
                !string.Equals(NormalizeCategory(item.Category), category, StringComparison.OrdinalIgnoreCase)))
            {
                section.Items.Add(salad);
            }

            sections.Add(section);
        }

        return sections;
    }

    public static string NormalizeCategory(string? category)
    {
        var trimmed = category?.Trim();
        if (string.IsNullOrEmpty(trimmed))
        {
            return "Non-Food";
        }

        if (string.Equals(trimmed, "Beverage", StringComparison.OrdinalIgnoreCase)
            || string.Equals(trimmed, "Beverages", StringComparison.OrdinalIgnoreCase)
            || string.Equals(trimmed, "Drinks", StringComparison.OrdinalIgnoreCase))
        {
            return "Drinks";
        }

        if (string.Equals(trimmed, "Prepared/Deli", StringComparison.OrdinalIgnoreCase)
            || string.Equals(trimmed, "Deli", StringComparison.OrdinalIgnoreCase))
        {
            return "Deli";
        }

        if (string.Equals(trimmed, "Mixed", StringComparison.OrdinalIgnoreCase)
            || string.Equals(trimmed, "Mix (dry-frozen)", StringComparison.OrdinalIgnoreCase)
            || string.Equals(trimmed, "Mix (dry+frozed)", StringComparison.OrdinalIgnoreCase)
            || string.Equals(trimmed, "Mix (dry + frozen)", StringComparison.OrdinalIgnoreCase)
            || string.Equals(trimmed, "Frozen", StringComparison.OrdinalIgnoreCase))
        {
            return "Mixed";
        }

        return trimmed;
    }

    public static string? GetCategoryImage(string? category) => NormalizeCategory(category).ToLowerInvariant() switch
    {
        "bakery" => "bread.jpg",
        "drinks" => "soda.jpg",
        "dairy" => "dairy.jpg",
        "meat" => "meat.jpg",
        "mixed" => "frozen.jpg",
        "deli" => "deli.jpg",
        "produce" => "produce_2.jpg",
        "toys" or "non-food" => "toys.jpg",
        _ => null
    };

    public event PropertyChangedEventHandler? PropertyChanged;
}