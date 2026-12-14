using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using FoodShareUSA.Models;
using FoodShareUSA.Services;

namespace FoodShareUSA.ViewModels;

public sealed class CheckoutViewModel : INotifyPropertyChanged
{
    private readonly ICartService cartService;
    private readonly IOrderService orderService;
    private bool isBusy;
    private string? errorMessage;
    private string? confirmationMessage;

    public CheckoutViewModel(ICartService cartService, IOrderService orderService)
    {
        this.cartService = cartService;
        this.orderService = orderService;
        PlaceOrderCommand = new Command(async () => await PlaceOrderAsync(), () => !IsBusy && cartService.Items.Count > 0);
        cartService.Changed += (_, _) =>
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(TotalPrice)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Items)));
            ((Command)PlaceOrderCommand).ChangeCanExecute();
        };
    }

    public string Title => "Checkout";

    public string Description => "Confirm your order for pickup.";

    public IReadOnlyList<CartItem> Items => cartService.Items;

    public decimal TotalPrice => cartService.TotalPrice;

    public bool IsBusy
    {
        get => isBusy;
        private set
        {
            if (SetProperty(ref isBusy, value))
            {
                ((Command)PlaceOrderCommand).ChangeCanExecute();
            }
        }
    }

    public string? ErrorMessage
    {
        get => errorMessage;
        private set => SetProperty(ref errorMessage, value);
    }

    public string? ConfirmationMessage
    {
        get => confirmationMessage;
        private set => SetProperty(ref confirmationMessage, value);
    }

    public ICommand PlaceOrderCommand { get; }

    public event PropertyChangedEventHandler? PropertyChanged;

    public async Task PlaceOrderAsync()
    {
        if (IsBusy || cartService.Items.Count == 0)
        {
            return;
        }

        IsBusy = true;
        ErrorMessage = null;
        ConfirmationMessage = null;

        try
        {
            var items = cartService.Items
                .Select(item => new OrderItem(
                    Guid.NewGuid(),
                    Guid.Empty,
                    item.RestaurantId,
                    item.MenuItemId,
                    item.RestaurantName,
                    item.Name,
                    item.UnitPrice,
                    item.Quantity))
                .ToArray();

            var order = new Order(
                Guid.NewGuid(),
                Guid.Empty,
                items,
                "Created",
                DateTimeOffset.UtcNow,
                null);

            var cartItems = cartService.Items.ToArray();
            var totalPrice = cartService.TotalPrice;
            var totalWeight = cartService.TotalWeight;
            var itemCount = cartService.ItemCount;

            var createdOrder = await orderService.CreateOrderAsync(order);
            var donor = (Restaurant?)null;
            cartService.Clear();
            ConfirmationMessage = $"Order {createdOrder.Id} was placed and added to the gleaner queue.";

            var snapshot = new DonorWaitingSnapshot(
                createdOrder.Id,
                donor,
                cartItems.FirstOrDefault()?.RestaurantName ?? "Donor",
                cartItems,
                totalPrice,
                totalWeight,
                itemCount,
                createdOrder.CreatedAt);
            await Shell.Current.GoToAsync("DonorWaiting", new ShellNavigationQueryParameters { ["snapshot"] = snapshot });
        }
        catch (HttpRequestException ex) when (ex.StatusCode == System.Net.HttpStatusCode.Unauthorized)
        {
            ErrorMessage = "Please log in as a food donor to get a gleaner.";
        }
        catch (HttpRequestException ex) when (ex.StatusCode == System.Net.HttpStatusCode.Forbidden)
        {
            ErrorMessage = "Only food donor accounts can request a gleaner.";
        }
        catch (Exception ex)
        {
            ErrorMessage = $"The order could not be placed. {ex.Message}";
        }
        finally
        {
            IsBusy = false;
            ((Command)PlaceOrderCommand).ChangeCanExecute();
        }
    }

    private bool SetProperty<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
        {
            return false;
        }

        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        return true;
    }
}
