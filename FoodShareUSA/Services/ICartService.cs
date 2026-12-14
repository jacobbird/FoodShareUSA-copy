using System.Collections.Specialized;
using System.Collections.ObjectModel;
using FoodShareUSA.Models;
using RestaurantMenuItem = FoodShareUSA.Models.MenuItem;

namespace FoodShareUSA.Services;

public interface ICartService
{
    ReadOnlyObservableCollection<CartItem> Items { get; }

    decimal TotalPrice { get; }

    decimal TotalWeight { get; }

    int ItemCount { get; }

    event EventHandler? Changed;

    void Add(RestaurantMenuItem menuItem, Restaurant restaurant);

    bool TryAddBananaBox(RestaurantMenuItem menuItem, Restaurant restaurant, int maximumQuantity);

    void Remove(CartItem item);

    void IncreaseQuantity(CartItem item);

    void DecreaseQuantity(CartItem item);

    void Clear();
}
