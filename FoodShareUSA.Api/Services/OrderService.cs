using FoodShareUSA.Api.Models;
using FoodShareUSA.Api.Repositories;

namespace FoodShareUSA.Api.Services;

public sealed class OrderService(IOrderRepository repository) : IOrderService
{
    public Task<Order?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        repository.GetByIdAsync(id, cancellationToken);

    public Task<IReadOnlyList<Order>> GetWaitingOrdersAsync(CancellationToken cancellationToken = default) =>
        repository.GetUnassignedOrdersAsync(cancellationToken);

    public Task<IReadOnlyList<Order>> GetByUserIdAsync(
        Guid userId,
        CancellationToken cancellationToken = default) =>
        repository.GetByUserIdAsync(userId, cancellationToken);

    public Task<IReadOnlyList<Order>> GetByRestaurantIdAsync(Guid restaurantId, CancellationToken cancellationToken = default, DateTimeOffset? from = null, DateTimeOffset? to = null) =>
        repository.GetByRestaurantIdAsync(restaurantId, cancellationToken, from, to);

    public Task<IReadOnlyList<Order>> GetByDriverIdAsync(Guid driverId, CancellationToken cancellationToken = default) =>
        repository.GetByDriverIdAsync(driverId, cancellationToken);

    public async Task<Order> CreateAsync(Order order, CancellationToken cancellationToken = default)
    {
        Validate(order);
        return await repository.CreateAsync(order, cancellationToken);
    }

    public Task<Order?> UpdateStatusAsync(
        Guid id,
        string status,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(status))
        {
            throw new OrderValidationException("Order status is required.");
        }

        var normalizedStatus = status.Trim();
        if (!OrderStatuses.All.Contains(normalizedStatus))
        {
            throw new OrderValidationException($"Unsupported order status '{normalizedStatus}'.");
        }

        return UpdateStatusWithTransitionValidationAsync(id, normalizedStatus, cancellationToken);
    }

    private async Task<Order?> UpdateStatusWithTransitionValidationAsync(
        Guid id,
        string nextStatus,
        CancellationToken cancellationToken)
    {
        var existing = await repository.GetByIdAsync(id, cancellationToken);
        if (existing is null)
        {
            return null;
        }

        if (!CanTransition(existing.Status, nextStatus))
        {
            throw new OrderValidationException(
                $"Invalid order status transition from '{existing.Status}' to '{nextStatus}'.");
        }

        return await repository.UpdateStatusAsync(id, nextStatus, cancellationToken);
    }

    private static bool CanTransition(string currentStatus, string nextStatus)
    {
        if (string.Equals(currentStatus, nextStatus, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return currentStatus switch
        {
            OrderStatuses.Created => string.Equals(nextStatus, OrderStatuses.AcceptedByRestaurant, StringComparison.OrdinalIgnoreCase),
            OrderStatuses.AcceptedByRestaurant => string.Equals(nextStatus, OrderStatuses.ReadyForPickup, StringComparison.OrdinalIgnoreCase),
            OrderStatuses.ReadyForPickup => string.Equals(nextStatus, OrderStatuses.AssignedToDriver, StringComparison.OrdinalIgnoreCase),
            OrderStatuses.AssignedToDriver => string.Equals(nextStatus, OrderStatuses.InTransit, StringComparison.OrdinalIgnoreCase),
            OrderStatuses.InTransit => string.Equals(nextStatus, OrderStatuses.Delivered, StringComparison.OrdinalIgnoreCase),
            OrderStatuses.Delivered => string.Equals(nextStatus, OrderStatuses.Completed, StringComparison.OrdinalIgnoreCase),
            OrderStatuses.Completed => false,
            _ => false
        };
    }

    public Task<Order?> UpdatePaymentStatusAsync(
        Guid id,
        string paymentStatus,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(paymentStatus))
        {
            throw new OrderValidationException("Payment status is required.");
        }

        return repository.UpdatePaymentStatusAsync(id, paymentStatus.Trim(), cancellationToken);
    }

    public async Task<Order?> ClaimWaitingOrderAsync(
        Guid id,
        Guid driverId,
        CancellationToken cancellationToken = default)
    {
        if (driverId == Guid.Empty)
        {
            throw new OrderValidationException("Driver ID is required.");
        }

        var existing = await repository.GetByIdAsync(id, cancellationToken);
        if (existing is null)
        {
            return null;
        }

        if (existing.DriverAssignment is not null)
        {
            return existing.DriverAssignment.DriverId == driverId
                ? existing
                : throw new OrderValidationException("Another gleaner has already accepted this request.");
        }

        var assignment = new DriverAssignment(id, driverId, DateTimeOffset.UtcNow);
        if (!await repository.TryClaimAsync(id, assignment, cancellationToken))
        {
            throw new OrderValidationException("This request is no longer available.");
        }

        return await repository.GetByIdAsync(id, cancellationToken);
    }

    public async Task<Order?> AssignDriverAsync(
        Guid id,
        Guid driverId,
        CancellationToken cancellationToken = default)
    {
        if (driverId == Guid.Empty)
        {
            throw new OrderValidationException("Driver ID is required.");
        }

        var existing = await repository.GetByIdAsync(id, cancellationToken);
        if (existing is null)
        {
            return null;
        }

        if (!string.Equals(existing.Status, OrderStatuses.ReadyForPickup, StringComparison.OrdinalIgnoreCase))
        {
            throw new OrderValidationException(
                $"Order must be in '{OrderStatuses.ReadyForPickup}' to accept by driver.");
        }

        if (existing.DriverAssignment is not null
            && existing.DriverAssignment.DriverId != driverId)
        {
            throw new OrderValidationException("Order is already assigned to another driver.");
        }

        if (existing.DriverAssignment is not null)
        {
            return existing.DriverAssignment.DriverId == driverId
                ? existing
                : throw new OrderValidationException("Order is already assigned to another driver.");
        }

        var assignment = new DriverAssignment(id, driverId, DateTimeOffset.UtcNow);
        if (!await repository.TryAssignDriverAsync(id, assignment, cancellationToken))
        {
            var current = await repository.GetByIdAsync(id, cancellationToken);
            if (current is null)
            {
                return null;
            }

            if (current.DriverAssignment?.DriverId == driverId)
            {
                return current;
            }

            throw new OrderValidationException("Order is already assigned to another driver or is no longer ready.");
        }

        return await repository.GetByIdAsync(id, cancellationToken);
    }

    public async Task<Order?> CompleteByDriverAsync(
        Guid id,
        Guid driverId,
        CancellationToken cancellationToken = default)
    {
        if (driverId == Guid.Empty)
        {
            throw new OrderValidationException("Driver ID is required.");
        }

        var existing = await repository.GetByIdAsync(id, cancellationToken);
        if (existing is null)
        {
            return null;
        }

        if (!string.Equals(existing.Status, OrderStatuses.InTransit, StringComparison.OrdinalIgnoreCase)
            && !string.Equals(existing.Status, OrderStatuses.Delivered, StringComparison.OrdinalIgnoreCase))
        {
            throw new OrderValidationException(
                $"Order must be in '{OrderStatuses.InTransit}' to complete by driver.");
        }

        if (existing.DriverAssignment is null || existing.DriverAssignment.DriverId != driverId)
        {
            throw new OrderValidationException("Order is not assigned to this driver.");
        }

        var delivered = await repository.UpdateStatusAsync(id, OrderStatuses.Delivered, cancellationToken);
        if (delivered is null)
        {
            return null;
        }

        return await repository.UpdateStatusAsync(id, OrderStatuses.Completed, cancellationToken);
    }

    private static void Validate(Order order)
    {
        if (order.Id == Guid.Empty)
        {
            throw new OrderValidationException("Order ID is required.");
        }

        if (order.Items is null || order.Items.Count == 0)
        {
            throw new OrderValidationException("At least one order item is required.");
        }

        if (order.Items.Any(item => item.Quantity <= 0 || item.UnitPrice < 0))
        {
            throw new OrderValidationException(
                "Order item quantity must be greater than zero and price cannot be negative.");
        }

        var calculatedTotal = order.Items.Sum(item => item.TotalPrice);
        if (order.TotalPrice != calculatedTotal)
        {
            throw new OrderValidationException(
                $"Order total {order.TotalPrice:0.00} does not match item total {calculatedTotal:0.00}.");
        }
    }
}
