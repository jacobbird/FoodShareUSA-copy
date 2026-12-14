using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using FoodShareUSA.Models;
using FoodShareUSA.Services;

namespace FoodShareUSA.ViewModels;

public sealed class DonorWaitingViewModel : INotifyPropertyChanged
{
    private readonly IGleanerQueueService queueService;
    private DonorWaitingSnapshot? snapshot;
    private GleanerQueueStatus? queueStatus;
    private string? queueMessage;

    public DonorWaitingViewModel(IGleanerQueueService queueService)
    {
        this.queueService = queueService;
        BackToDonorsCommand = new Command(async () => await Shell.Current.GoToAsync("//DonorRequests"));
    }

    public string Title => "Donor Waiting";

    public ICommand BackToDonorsCommand { get; }

    public IReadOnlyList<CartItem> Items => snapshot?.Items ?? [];

    public string OrderNumber => snapshot is null ? string.Empty : $"Order {snapshot.OrderId}";

    public string DonorName => snapshot?.Donor?.Name ?? snapshot?.DonorName ?? "Donor";

    public string DonorDescription => snapshot?.Donor?.Description ?? string.Empty;

    public string DonorAddress => snapshot?.Donor?.Address ?? string.Empty;

    public string DonorAvailability => snapshot?.Donor?.Availability ?? string.Empty;

    public string CartSummary => snapshot is null
        ? string.Empty
        : $"{snapshot.ItemCount} item{(snapshot.ItemCount == 1 ? string.Empty : "s")} | {snapshot.TotalWeight:0.##} lbs";

    public string TotalPrice => snapshot is null ? string.Empty : $"Total: {snapshot.TotalPrice:C}";

    public string OrderGuid => snapshot is null ? string.Empty : snapshot.OrderId.ToString("D");

    public string PlacedDate => snapshot is null ? string.Empty : snapshot.PlacedAt.ToLocalTime().ToString("D");

    public string PlacedTime => snapshot is null ? string.Empty : snapshot.PlacedAt.ToLocalTime().ToString("T");

    public string TotalWeightText => snapshot is null ? string.Empty : $"{snapshot.TotalWeight:0.##} lbs";

    public string PlacedAt => snapshot is null ? string.Empty : $"Placed {snapshot.PlacedAt.ToLocalTime():g}";

    public string CrewName => queueStatus?.Crew ?? "Assigning a gleaner crew...";

    public string PositionText
    {
        get
        {
            if (queueStatus is null)
            {
                return queueMessage ?? "Finding your place in line...";
            }

            return queueStatus.IsWaiting
                ? $"#{queueStatus.Position} in line of {queueStatus.CrewQueueLength}"
                : "Your cart has left the waiting line.";
        }
    }

    public bool GleanerObtained => queueStatus is { IsWaiting: false };

    public string GleanerStatusText => queueStatus is null
        ? "Looking for a gleaner..."
        : queueStatus.IsWaiting
            ? $"No gleaner yet. {queueStatus.Crew} will pick up your order when it reaches the front of the line."
            : $"Gleaner obtained: {queueStatus.Crew} has your order.";

    public Color GleanerStatusColor => GleanerObtained ? Colors.Green : Colors.DarkOrange;

    public string OrderStatus => queueStatus?.OrderStatus ?? "Created";

    public void ApplySnapshot(DonorWaitingSnapshot value)
    {
        snapshot = value;
        queueStatus = null;
        queueMessage = null;
        Raise(string.Empty);
    }

    public async Task RefreshQueueAsync(CancellationToken cancellationToken = default)
    {
        if (snapshot is null)
        {
            return;
        }

        try
        {
            queueStatus = await queueService.GetStatusAsync(snapshot.OrderId, cancellationToken);
            queueMessage = queueStatus is null ? "Your place in line could not be found." : null;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            queueMessage ??= "Your place in line could not be loaded. Retrying...";
        }

        Raise(nameof(CrewName));
        Raise(nameof(PositionText));
        Raise(nameof(OrderStatus));
        Raise(nameof(GleanerObtained));
        Raise(nameof(GleanerStatusText));
        Raise(nameof(GleanerStatusColor));
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void Raise([CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}
