using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Input;
using FoodShareUSA.Models;
using FoodShareUSA.Services;

namespace FoodShareUSA.ViewModels;

public sealed class CartViewModel : INotifyPropertyChanged
{
    private readonly ICartService cartService;

    private readonly CheckoutViewModel? checkout;

    public CartViewModel(ICartService cartService, CheckoutViewModel? checkout = null)
    {
        this.cartService = cartService;
        this.checkout = checkout;
        if (checkout is not null)
        {
            checkout.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName is nameof(CheckoutViewModel.ErrorMessage) or nameof(CheckoutViewModel.IsBusy))
                {
                    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(e.PropertyName));
                }
            };
        }

        RemoveCommand = new Command<CartItem?>(Remove);
        IncreaseQuantityCommand = new Command<CartItem?>(IncreaseQuantity);
        DecreaseQuantityCommand = new Command<CartItem?>(DecreaseQuantity);
        CheckoutCommand = new Command(async () => await GetGleanerAsync());
        BrowseRestaurantsCommand = new Command(async () => await BrowseRestaurantsAsync());
        cartService.Changed += (_, _) => NotifyCartChanged();
    }

    public ReadOnlyObservableCollection<CartItem> Items => cartService.Items;

    public string Title => "Your Cart";

    public string Description => "Review the food you have selected for pickup.";

    public string EmptyMessage => "Your cart is empty.";

    public string BrowseMessage => "Browse donors to find food to share.";

    public string? RestaurantName => Items.FirstOrDefault()?.RestaurantName;

    public decimal TotalPrice => cartService.TotalPrice;

    public decimal TotalWeight => cartService.TotalWeight;

    public int ItemCount => cartService.ItemCount;

    public bool IsEmpty => Items.Count == 0;

    public ICommand RemoveCommand { get; }

    public ICommand IncreaseQuantityCommand { get; }

    public ICommand DecreaseQuantityCommand { get; }

    public ICommand CheckoutCommand { get; }

    public bool IsBusy => checkout?.IsBusy ?? false;

    public string? ErrorMessage => checkout?.ErrorMessage;

    public ICommand BrowseRestaurantsCommand { get; }

    public event PropertyChangedEventHandler? PropertyChanged;

    public void Refresh() => NotifyCartChanged();

    private void Remove(CartItem? item)
    {
        if (item is not null)
        {
            cartService.Remove(item);
        }
    }

    private void IncreaseQuantity(CartItem? item)
    {
        if (item is not null)
        {
            cartService.IncreaseQuantity(item);
        }
    }

    private void DecreaseQuantity(CartItem? item)
    {
        if (item is not null)
        {
            cartService.DecreaseQuantity(item);
        }
    }

    private async Task GetGleanerAsync()
    {
        if (checkout is null)
        {
            await Shell.Current.GoToAsync("Checkout");
            return;
        }

        await checkout.PlaceOrderAsync();
        if (!string.IsNullOrEmpty(checkout.ErrorMessage))
        {
            await Shell.Current.DisplayAlertAsync("Get a Gleaner", checkout.ErrorMessage, "OK");
        }
    }

    private static Task BrowseRestaurantsAsync()
    {
        return Shell.Current.GoToAsync("//RestaurantList");
    }

    private void NotifyCartChanged()
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(TotalPrice)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(TotalWeight)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ItemCount)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsEmpty)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(RestaurantName)));
    }
}