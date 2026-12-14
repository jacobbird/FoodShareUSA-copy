using Microsoft.Extensions.DependencyInjection;
using FoodShareUSA.Models;
using FoodShareUSA.Services;
using FoodShareUSA.ViewModels;

namespace FoodShareUSA;

public partial class RestaurantListPage : ContentPage
{
    public RestaurantListPage()
    {
        InitializeComponent();
        var services = IPlatformApplication.Current?.Services
            ?? throw new InvalidOperationException("The MAUI service provider is unavailable.");

        BindingContext = new RestaurantListViewModel(services.GetRequiredService<IRestaurantService>());
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        var roles = (Shell.Current as AppShell)?.CurrentRoles;
        var isDonor = roles?.Contains("Restaurant", StringComparer.OrdinalIgnoreCase) == true;
        DonorManagement.IsVisible = isDonor;
        RestaurantsCollection.IsVisible = !isDonor;

        if (isDonor)
        {
            await LoadOwnDonorAsync();
        }
        else
        {
            await ((RestaurantListViewModel)BindingContext).LoadAsync();
        }
    }

    private async Task LoadOwnDonorAsync()
    {
        try
        {
            var services = IPlatformApplication.Current?.Services
                ?? throw new InvalidOperationException("The MAUI service provider is unavailable.");
            var restaurantService = services.GetRequiredService<IRestaurantService>();
            var restaurant = await restaurantService.GetMyRestaurantAsync();

            DonorNameEntry.Text = restaurant?.Name;
            DonorDescriptionEditor.Text = restaurant?.Description;
            DonorAddressEntry.Text = restaurant?.Address;
            DonorHoursEntry.Text = restaurant?.Availability;
            DonorFormStatus.Text = restaurant is null ? "No donor listing exists yet." : string.Empty;
            UpdateDonorPreview(restaurant);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or UnauthorizedAccessException)
        {
            DonorFormStatus.Text = "Your donor listing could not be loaded.";
        }
    }

    private async void OnSaveDonorClicked(object? sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(DonorNameEntry.Text)
            || string.IsNullOrWhiteSpace(DonorDescriptionEditor.Text)
            || string.IsNullOrWhiteSpace(DonorAddressEntry.Text)
            || string.IsNullOrWhiteSpace(DonorHoursEntry.Text))
        {
            DonorFormStatus.Text = "Complete all donor listing fields.";
            return;
        }

        try
        {
            var services = IPlatformApplication.Current?.Services
                ?? throw new InvalidOperationException("The MAUI service provider is unavailable.");
            var restaurantService = services.GetRequiredService<IRestaurantService>();
            var restaurant = await restaurantService.SaveMyRestaurantAsync(new Restaurant(
                Guid.Empty,
                DonorNameEntry.Text.Trim(),
                DonorDescriptionEditor.Text.Trim(),
                DonorAddressEntry.Text.Trim(),
                DonorHoursEntry.Text.Trim()));

            DonorNameEntry.Text = restaurant.Name;
            DonorDescriptionEditor.Text = restaurant.Description;
            DonorAddressEntry.Text = restaurant.Address;
            DonorHoursEntry.Text = restaurant.Availability;
            DonorFormStatus.Text = "Donor listing saved.";
            UpdateDonorPreview(restaurant);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or InvalidOperationException)
        {
            DonorFormStatus.Text = "Your donor listing could not be saved.";
        }
    }

    private Restaurant? ownRestaurant;

    private void UpdateDonorPreview(Restaurant? restaurant)
    {
        ownRestaurant = restaurant;
        var hasListing = restaurant is not null;
        DonorListingPreview.IsVisible = hasListing;
        if (!hasListing)
        {
            DonorPreviewName.Text = string.Empty;
            DonorPreviewDescription.Text = string.Empty;
            DonorPreviewAddress.Text = string.Empty;
            DonorPreviewHours.Text = string.Empty;
            return;
        }

        DonorPreviewName.Text = restaurant.Name;
        DonorPreviewDescription.Text = restaurant.Description;
        DonorPreviewAddress.Text = $"Address: {restaurant.Address}";
        DonorPreviewHours.Text = $"Hours: {restaurant.Availability}";
    }

    private async void OnDeleteDonorClicked(object? sender, EventArgs e)
    {
        var confirmed = await DisplayAlertAsync(
            "Delete donor listing",
            "Delete your donor listing? You can create it again later.",
            "Delete",
            "Cancel");
        if (!confirmed)
        {
            return;
        }

        try
        {
            var services = IPlatformApplication.Current?.Services
                ?? throw new InvalidOperationException("The MAUI service provider is unavailable.");
            var restaurantService = services.GetRequiredService<IRestaurantService>();
            await restaurantService.DeleteMyRestaurantAsync();

            DonorNameEntry.Text = string.Empty;
            DonorDescriptionEditor.Text = string.Empty;
            DonorAddressEntry.Text = string.Empty;
            DonorHoursEntry.Text = string.Empty;
            DonorFormStatus.Text = "Donor listing deleted.";
            UpdateDonorPreview(null);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or InvalidOperationException)
        {
            DonorFormStatus.Text = "Your donor listing could not be deleted.";
        }
    }

    private async void OnPreviewMenuClicked(object? sender, EventArgs e)
    {
        if (ownRestaurant is not null)
        {
            await ((RestaurantListViewModel)BindingContext).SelectRestaurantCommand.ExecuteAsync(ownRestaurant);
        }
    }

    private async void OnPreviewMapClicked(object? sender, EventArgs e)
    {
        if (ownRestaurant is not null)
        {
            await ((RestaurantListViewModel)BindingContext).OpenMapCommand.ExecuteAsync(ownRestaurant);
        }
    }

    private async void OnViewRestaurantClicked(object? sender, EventArgs e)
    {
        if (sender is Button { CommandParameter: Restaurant restaurant })
        {
            await ((RestaurantListViewModel)BindingContext).SelectRestaurantCommand.ExecuteAsync(restaurant);
        }
    }

    private async void OnShowOnMapClicked(object? sender, EventArgs e)
    {
        if (sender is Button { CommandParameter: Restaurant restaurant })
        {
            await ((RestaurantListViewModel)BindingContext).OpenMapCommand.ExecuteAsync(restaurant);
        }
    }
}
