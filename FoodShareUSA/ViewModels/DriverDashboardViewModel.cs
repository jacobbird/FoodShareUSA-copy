using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using FoodShareUSA.Models;
using FoodShareUSA.Services;

namespace FoodShareUSA.ViewModels;

public sealed class DriverDashboardViewModel : INotifyPropertyChanged
{
    private readonly IOrderWorkflowClient client;
    private readonly IDeviceLocationService locationService;
    private bool isBusy;
    private string? message;
    private CancellationTokenSource? refreshCancellation;

    public DriverDashboardViewModel(IOrderWorkflowClient client, IDeviceLocationService locationService)
    {
        this.client = client;
        this.locationService = locationService;
        CheckInCommand = new Command(async () => await CheckInAsync());
        AcceptCommand = new Command<OrderWorkflowDto>(async order => await RespondAsync(order, true));
        AcceptRequestCommand = new Command<OrderWorkflowDto>(async order => await AcceptRequestAsync(order));
        DeclineCommand = new Command<OrderWorkflowDto>(async order => await RespondAsync(order, false));
        RouteCommand = new Command<OrderWorkflowDto>(async order => { if (order is not null) await client.OpenRouteAsync(order); });
        RefreshCommand = new Command(async () => await LoadAsync());
    }

    public ObservableCollection<OrderWorkflowDto> Offers { get; } = [];
    public ObservableCollection<OrderWorkflowDto> ActiveOrders { get; } = [];
    public ObservableCollection<OrderWorkflowDto> OpenRequests { get; } = [];
    public ICommand AcceptRequestCommand { get; }
    public ICommand AcceptCommand { get; }
    public ICommand DeclineCommand { get; }
    public ICommand RouteCommand { get; }
    public ICommand RefreshCommand { get; }
    public ICommand CheckInCommand { get; }
    public string? Message { get => message; private set => SetProperty(ref message, value); }
    public bool IsBusy { get => isBusy; private set => SetProperty(ref isBusy, value); }
    public event PropertyChangedEventHandler? PropertyChanged;

    public async Task StartAsync()
    {
        await LoadAsync();
        refreshCancellation?.Cancel();
        refreshCancellation = new CancellationTokenSource();
        _ = RefreshLoopAsync(refreshCancellation.Token);
    }

    public void Stop() => refreshCancellation?.Cancel();

    private async Task RefreshLoopAsync(CancellationToken cancellationToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(10));
        try
        {
            while (await timer.WaitForNextTickAsync(cancellationToken))
            {
                await LoadAsync(cancellationToken);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
    }

    private async Task LoadAsync(CancellationToken cancellationToken = default)
    {
        if (IsBusy) return;
        IsBusy = true;
        try
        {
            var queue = await client.GetDriverQueueAsync(cancellationToken);
            Replace(Offers, queue.Offers);
            Replace(ActiveOrders, queue.ActiveOrders);
            Replace(OpenRequests, await client.GetOpenRequestsAsync(cancellationToken));
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            Message = "Could not refresh driver orders.";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task CheckInAsync()
    {
        try
        {
            var location = await locationService.GetCurrentLocationAsync();
            if (location is null)
            {
                Message = "Could not get your location. Turn on location access and try again.";
                return;
            }

            await client.CheckInDriverAsync(location.Latitude, location.Longitude);
            Message = "Checked in. You can now receive pickup requests.";
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            Message = "Check-in failed. Make sure you are logged in as a gleaner.";
        }
    }

    private async Task AcceptRequestAsync(OrderWorkflowDto? order)
    {
        if (order is null) return;
        try
        {
            await client.AcceptRequestAsync(order.Id);
            Message = "Request accepted. It is now in your active pickups.";
            await LoadAsync();
        }
        catch (HttpRequestException)
        {
            Message = "This request is no longer available. Refresh and try again.";
            await LoadAsync();
        }
    }

    private async Task RespondAsync(OrderWorkflowDto? order, bool accept)
    {
        if (order is null) return;
        try
        {
            await client.RespondToDriverOfferAsync(order.Id, accept);
            await LoadAsync();
        }
        catch (HttpRequestException)
        {
            Message = "This offer is no longer available. Refresh and try again.";
        }
    }

    private static void Replace(ObservableCollection<OrderWorkflowDto> target, IEnumerable<OrderWorkflowDto> source)
    {
        target.Clear();
        foreach (var item in source.OrderByDescending(order => order.CreatedAt)) target.Add(item);
    }

    private void SetProperty<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return;
        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
