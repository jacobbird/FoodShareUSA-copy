using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using FoodShareUSA.Models;
using FoodShareUSA.Services;

namespace FoodShareUSA.ViewModels;

public sealed record DonorOrderRow(OrderWorkflowDto Order, decimal TotalWeight)
{
    public string OrderGuid => Order.Id.ToString("D");
    public string Date => Order.CreatedAt.ToLocalTime().ToString("D");
    public string Time => Order.CreatedAt.ToLocalTime().ToString("T");
    public string WeightText => $"{TotalWeight:0.##} lbs";
    public string Status => Order.Status;
    public string PaymentStatus => Order.PaymentStatus;
    public decimal TotalPrice => Order.TotalPrice;
    public IReadOnlyList<OrderWorkflowItem> Items => Order.Items;
    public string StatusLabel => Order.Status switch
    {
        "AssignedToDriver" => "Gleaner accepted",
        "InTransit" => "Arrived",
        "Delivered" => "Food handed off",
        "Completed" => "Complete",
        _ => "Waiting for a gleaner"
    };

    public string ProgressText => Order.Status switch
    {
        "AssignedToDriver" => "A gleaner accepted your request and is on the way.",
        "InTransit" => "The gleaner has arrived and is picking up.",
        "Delivered" => "The food has been handed off.",
        "Completed" => "Pickup complete. Thank you for donating!",
        _ => "Waiting for a gleaner to accept."
    };

    public string? NextStatus => Order.Status switch
    {
        "AssignedToDriver" => "InTransit",
        "InTransit" => "Delivered",
        "Delivered" => "Completed",
        _ => null
    };

    public string NextActionText => Order.Status switch
    {
        "AssignedToDriver" => "Gleaner has arrived",
        "InTransit" => "Food handed off",
        "Delivered" => "Confirm pickup complete",
        _ => string.Empty
    };

    public bool HasNextAction => NextStatus is not null;

    public bool CanCheckIn => Order.Status == "AssignedToDriver";

    public bool IsCheckedIn => Order.Status is "InTransit" or "Delivered" or "Completed";

    public string GleanerText => Order.DriverAssignment is null
        ? "Waiting for a gleaner"
        : $"Gleaner assigned {Order.DriverAssignment.AssignedAt.ToLocalTime():g}";
}

public sealed class DonorStatusViewModel : INotifyPropertyChanged
{
    private readonly IOrderWorkflowClient client;
    private readonly IRestaurantService restaurantService;
    private bool isBusy;
    private bool filterByDate;
    private DateTime selectedDate = DateTime.Today;
    private string? message;
    private CancellationTokenSource? refreshCancellation;

    public DonorStatusViewModel(IOrderWorkflowClient client, IRestaurantService restaurantService)
    {
        this.client = client;
        this.restaurantService = restaurantService;
        RefreshCommand = new Command(async () => await LoadAsync());
        AdvanceCommand = new Command<DonorOrderRow>(async row => await AdvanceAsync(row));
        ArrivedCommand = new Command(async () => await AdvanceAsync(CurrentRequest is { CanCheckIn: true } row ? row : null));
        SearchDateCommand = new Command(async () => { filterByDate = true; PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(FilterText))); await LoadAsync(); });
        ShowRecentCommand = new Command(async () => { filterByDate = false; PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(FilterText))); await LoadAsync(); });
    }

    public ObservableCollection<DonorOrderRow> Orders { get; } = [];

    public ICommand RefreshCommand { get; }

    public ICommand AdvanceCommand { get; }

    public ICommand ArrivedCommand { get; }

    // Request #1 is the most recent one that has not been completed.
    public DonorOrderRow? CurrentRequest => Orders.Where(o => o.Status != "Completed").OrderByDescending(o => o.Order.CreatedAt).FirstOrDefault();

    public bool HasCurrentRequest => CurrentRequest is not null;

    public string CurrentTitle => CurrentRequest is { } row ? $"Request #1 - {row.OrderGuid[..8]}" : "No open requests";

    public string CurrentProgress => CurrentRequest?.ProgressText ?? "You have no requests waiting.";

    public string ArrivedText => CurrentRequest is { IsCheckedIn: true } row
        ? $"Gleaners have arrived (request {row.OrderGuid[..8]})"
        : string.Empty;

    public bool IsCurrentArrived => CurrentRequest is { IsCheckedIn: true };

    public bool CanMarkArrived => CurrentRequest is { CanCheckIn: true };

    public ICommand SearchDateCommand { get; }

    public ICommand ShowRecentCommand { get; }

    public DateTime SelectedDate { get => selectedDate; set => SetProperty(ref selectedDate, value); }

    public string FilterText => filterByDate ? $"Showing requests from {selectedDate:D}" : "Showing recent requests";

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

    private async Task AdvanceAsync(DonorOrderRow? row)
    {
        if (row?.NextStatus is not { } next)
        {
            return;
        }

        try
        {
            await client.UpdateRestaurantOrderStatusAsync(row.Order.Id, next);
            Message = null;
        }
        catch (HttpRequestException)
        {
            Message = "Could not update this pickup. Refresh and try again.";
        }

        await LoadAsync();
    }

    private async Task LoadAsync(CancellationToken cancellationToken = default)
    {
        if (IsBusy)
        {
            return;
        }

        IsBusy = true;
        try
        {
            // The picked date covers that whole local day.
            DateTimeOffset? from = filterByDate ? new DateTimeOffset(selectedDate.Date) : null;
            var orders = await client.GetRestaurantQueueAsync(cancellationToken, from, from?.AddDays(1));
            Orders.Clear();
            foreach (var order in orders.OrderByDescending(o => o.CreatedAt))
            {
                Orders.Add(new DonorOrderRow(order, await GetWeightAsync(order)));
            }

            Message = null;
            foreach (var name in new[] { nameof(CurrentRequest), nameof(HasCurrentRequest), nameof(CurrentTitle), nameof(CurrentProgress), nameof(ArrivedText), nameof(IsCurrentArrived), nameof(CanMarkArrived) })
            {
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
            }
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            Message = "Could not load your donor orders. Make sure you are logged in as a food donor.";
        }
        finally
        {
            IsBusy = false;
        }
    }

    // Weights are stored with the donor's menu, not on the API order.
    private async Task<decimal> GetWeightAsync(OrderWorkflowDto order)
    {
        var weights = new Dictionary<Guid, decimal>();
        foreach (var donorId in order.Items.Select(item => item.RestaurantId).Distinct())
        {
            foreach (var menuItem in await restaurantService.GetMenuAsync(donorId))
            {
                weights[menuItem.Id] = menuItem.Weight;
            }
        }

        return order.Items.Sum(item => (weights.TryGetValue(item.MenuItemId, out var weight) ? weight : 0m) * item.Quantity);
    }

    private void SetProperty<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
        {
            return;
        }

        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
