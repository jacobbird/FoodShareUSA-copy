using FoodShareUSA.ViewModels;
using FoodShareUSA.Services;
using FoodShareUSA.Models;
using Microsoft.Extensions.DependencyInjection;

namespace FoodShareUSA;

public partial class SchedulePickupPage : ContentPage
{
    public SchedulePickupPage()
    {
        InitializeComponent();
        var services = IPlatformApplication.Current?.Services
            ?? throw new InvalidOperationException("The MAUI service provider is unavailable.");
        BindingContext = new SchedulePickupViewModel(
            services.GetRequiredService<IRestaurantService>(),
            services.GetRequiredService<IPickupScheduleApi>());
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        var viewModel = (SchedulePickupViewModel)BindingContext;
        await viewModel.LoadRestaurantsAsync();
        await viewModel.LoadSchedulesAsync();
    }
}
