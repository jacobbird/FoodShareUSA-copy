using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using CommunityToolkit.Mvvm.Input;
using FoodShareUSA.Models;
using FoodShareUSA.Services;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Devices.Sensors;

namespace FoodShareUSA.ViewModels;

public sealed class RestaurantListViewModel : INotifyPropertyChanged
{
    private readonly IRestaurantService restaurantService;
    private bool isBusy;
    private string? errorMessage;

    public RestaurantListViewModel(IRestaurantService restaurantService)
    {
        this.restaurantService = restaurantService;
        SelectRestaurantCommand = new AsyncRelayCommand<Restaurant>(SelectRestaurantAsync);
        OpenMapCommand = new AsyncRelayCommand<Restaurant>(OpenMapAsync);
    }

    public string Title => "Food Donors";

    public string Description => "Discover donors sharing food with the community.";

    public ObservableCollection<Restaurant> Restaurants { get; } = [];

    public IAsyncRelayCommand<Restaurant> SelectRestaurantCommand { get; }

    public IAsyncRelayCommand<Restaurant> OpenMapCommand { get; }

    public bool IsBusy
    {
        get => isBusy;
        private set => SetProperty(ref isBusy, value);
    }

    public string? ErrorMessage
    {
        get => errorMessage;
        private set => SetProperty(ref errorMessage, value);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    private async Task SelectRestaurantAsync(Restaurant? restaurant)
    {
        if (restaurant is null)
        {
            return;
        }

        await Shell.Current.GoToAsync($"RestaurantDetail?restaurantId={restaurant.Id}");
    }

    private async Task OpenMapAsync(Restaurant? restaurant)
    {
        if (restaurant is null)
        {
            return;
        }

        try
        {
            await Map.Default.OpenAsync(new Placemark { Thoroughfare = restaurant.Address }, new MapLaunchOptions
            {
                Name = restaurant.Name,
                NavigationMode = NavigationMode.None
            });
        }
        catch (Exception ex) when (ex is FeatureNotSupportedException or InvalidOperationException)
        {
            ErrorMessage = $"Unable to open the map for {restaurant.Name}.";
        }
    }

    public async Task LoadAsync(CancellationToken cancellationToken = default)
    {
        if (IsBusy)
        {
            return;
        }

        IsBusy = true;
        ErrorMessage = null;

        try
        {
            var restaurants = await restaurantService.GetRestaurantsAsync(cancellationToken);

            Restaurants.Clear();

            foreach (var restaurant in restaurants)
            {
                Restaurants.Add(restaurant);
            }
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            ErrorMessage = "Food Donors could not be loaded. Please try again.";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void SetProperty<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
        {
            return;
        }

        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
