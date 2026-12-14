using System.ComponentModel;

namespace FoodShareUSA.Models;

public sealed record MenuItem(
    Guid Id,
    string Name,
    string Description,
    decimal Weight,
    decimal UnitPrice,
    bool IsAvailable,
    string Category = "Non-Food") : INotifyPropertyChanged
{
    private int cartQuantity;

    public string? CategoryImage => MenuCategorySection.GetCategoryImage(Category);

    public bool IsBananaBox => string.Equals(Name, "Banana Box", StringComparison.OrdinalIgnoreCase);

    public bool IsGardenSalad => string.Equals(Name, "Garden Salad", StringComparison.OrdinalIgnoreCase);

    public bool IsProduce => string.Equals(Category, "Produce", StringComparison.OrdinalIgnoreCase);

    public bool IsBakery => string.Equals(Category, "Bakery", StringComparison.OrdinalIgnoreCase);

    public bool IsBeverage => string.Equals(Category, "Beverage", StringComparison.OrdinalIgnoreCase);

    public bool IsDairy => string.Equals(Category, "Dairy", StringComparison.OrdinalIgnoreCase);

    public bool IsMeat => string.Equals(Category, "Meat", StringComparison.OrdinalIgnoreCase);

    public bool IsFrozen => Category.Contains("frozen", StringComparison.OrdinalIgnoreCase);

    public bool IsToys => string.Equals(Category, "Toys", StringComparison.OrdinalIgnoreCase)
        || string.Equals(Category, "Non-Food", StringComparison.OrdinalIgnoreCase);

    public bool IsDeli => Category.Contains("deli", StringComparison.OrdinalIgnoreCase);

    public bool UsesSmallFont => IsDairy;

    public bool UsesProduceDairyFormatting => IsProduce || IsDairy;

    public bool ShowQuantityControls => IsBananaBox || IsBakery || UsesProduceDairyFormatting;

    public bool ShowAddToCartButton => !IsBananaBox && (UsesProduceDairyFormatting || !ShowQuantityControls);

    public string QuantityUnitLabel => IsBananaBox ? "Boxes" : "Quantity";

    public const decimal PoundsPerBox = 40m;

        public decimal UnitWeight => PoundsPerBox;

    public string DisplayName => IsBananaBox
        ? $"x{CartQuantity} Banana Box | Weight Each: 40 lbs"
        : Name;

    public bool ShowWeightSummary => true;

    public int CartQuantity
    {
        get => cartQuantity;
        set
        {
            if (cartQuantity == value)
            {
                return;
            }

            cartQuantity = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CartQuantity)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(DisplayName)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CanDecreaseQuantity)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CartQuantityLabel)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(WeightSummary)));
        }
    }

    public bool CanDecreaseQuantity => CartQuantity > 0;

    public decimal TotalWeight => UnitWeight * CartQuantity;

    public string WeightSummary => $"Units: Box | 40 lbs per box | Total: {TotalWeight:0.##} lbs";

    public string CartQuantityLabel => IsBananaBox
        ? $"Boxes: {CartQuantity}"
        : $"Quantity: {CartQuantity}";

    public event PropertyChangedEventHandler? PropertyChanged;
}
