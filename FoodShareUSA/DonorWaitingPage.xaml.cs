using FoodShareUSA.Models;
using FoodShareUSA.Services;
using FoodShareUSA.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace FoodShareUSA;

public partial class DonorWaitingPage : ContentPage, IQueryAttributable
{
    private readonly DonorWaitingViewModel viewModel;
    private IDispatcherTimer? refreshTimer;

    public DonorWaitingPage()
    {
        InitializeComponent();
        var services = IPlatformApplication.Current?.Services
            ?? throw new InvalidOperationException("The MAUI service provider is unavailable.");

        viewModel = new DonorWaitingViewModel(services.GetRequiredService<IGleanerQueueService>());
        BindingContext = viewModel;
    }

    public async void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue("snapshot", out var value) && value is DonorWaitingSnapshot snapshot)
        {
            viewModel.ApplySnapshot(snapshot);
            await viewModel.RefreshQueueAsync();
        }
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        refreshTimer = Dispatcher.CreateTimer();
        refreshTimer.Interval = TimeSpan.FromSeconds(10);
        refreshTimer.Tick += async (_, _) => await viewModel.RefreshQueueAsync();
        refreshTimer.Start();
    }

    protected override void OnDisappearing()
    {
        refreshTimer?.Stop();
        refreshTimer = null;
        base.OnDisappearing();
    }
}
