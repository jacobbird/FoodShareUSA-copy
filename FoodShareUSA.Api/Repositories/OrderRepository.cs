using FoodShareUSA.Api.Data;
using FoodShareUSA.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace FoodShareUSA.Api.Repositories;

public sealed class OrderRepository(AppDbContext dbContext) : IOrderRepository
{
    public async Task<Order?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await dbContext.Orders
            .AsNoTracking()
            .SingleOrDefaultAsync(order => order.Id == id, cancellationToken);

        return entity is null ? null : await ToModelAsync(entity, cancellationToken);
    }

    public async Task<IReadOnlyList<Order>> GetByUserIdAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var entities = await dbContext.Orders
            .AsNoTracking()
            .Where(order => order.UserId == userId)
            .ToArrayAsync(cancellationToken);

        entities = entities
            .OrderByDescending(order => order.CreatedAt)
            .ToArray();

        var orders = new List<Order>(entities.Length);
        foreach (var entity in entities)
        {
            orders.Add(await ToModelAsync(entity, cancellationToken));
        }

        return orders;
    }

    public async Task<IReadOnlyList<Order>> GetByRestaurantIdAsync(
        Guid restaurantId,
        CancellationToken cancellationToken = default,
        DateTimeOffset? from = null,
        DateTimeOffset? to = null)
    {
        var entities = await dbContext.Orders
            .AsNoTracking()
            .Where(order => order.UserId == restaurantId
                || dbContext.OrderItems.Any(item => item.OrderId == order.Id && item.RestaurantId == restaurantId))
            .ToArrayAsync(cancellationToken);

        // Requests placed before orders were tied to accounts have no owner, so show those from the last day.
        var accountIds = (await dbContext.Users.AsNoTracking().Select(user => user.Id).ToArrayAsync(cancellationToken)).ToHashSet();
        // A date range looks up older requests; without one only the last day of unowned requests is included.
        var rangeStart = from ?? DateTimeOffset.UtcNow.AddDays(-1);
        var rangeEnd = to ?? DateTimeOffset.MaxValue;
        if (from is not null || to is not null)
        {
            entities = entities.Where(order => order.CreatedAt >= rangeStart && order.CreatedAt < rangeEnd).ToArray();
        }

        var knownIds = entities.Select(order => order.Id).ToHashSet();
        var recent = (await dbContext.Orders.AsNoTracking().ToArrayAsync(cancellationToken))
            .Where(order => order.CreatedAt >= rangeStart && order.CreatedAt < rangeEnd
                && !knownIds.Contains(order.Id)
                && !accountIds.Contains(order.UserId.ToString()));
        entities = entities.Concat(recent).OrderByDescending(order => order.CreatedAt).ToArray();

        var orders = new List<Order>(entities.Length);
        foreach (var entity in entities)
        {
            orders.Add(await ToModelAsync(entity, cancellationToken));
        }

        return orders;
    }

    public async Task<IReadOnlyList<Order>> GetByDriverIdAsync(
        Guid driverId,
        CancellationToken cancellationToken = default)
    {
        var entities = await dbContext.Orders
            .AsNoTracking()
            .Where(order => order.DriverAssignment != null && order.DriverAssignment.DriverId == driverId
                && order.Status != OrderStatuses.Completed)
            .ToArrayAsync(cancellationToken);

        entities = entities.OrderByDescending(order => order.CreatedAt).ToArray();

        var orders = new List<Order>(entities.Length);
        foreach (var entity in entities)
        {
            orders.Add(await ToModelAsync(entity, cancellationToken));
        }

        return orders;
    }

    public async Task<IReadOnlySet<Guid>> GetBusyDriverIdsAsync(CancellationToken cancellationToken = default)
    {
        var driverIds = await dbContext.Orders
            .AsNoTracking()
            .Where(order => order.DriverAssignment != null
                && order.Status != OrderStatuses.Delivered
                && order.Status != OrderStatuses.Completed
                && order.Status != OrderStatuses.ReadyForPickup)
            .Select(order => order.DriverAssignment!.DriverId)
            .ToArrayAsync(cancellationToken);

        return driverIds.ToHashSet();
    }

    public async Task<IReadOnlyList<Order>> GetUnassignedReadyForPickupAsync(
        CancellationToken cancellationToken = default)
    {
        var entities = await dbContext.Orders
            .AsNoTracking()
            .Where(order => order.Status == OrderStatuses.ReadyForPickup
                && order.DriverAssignment == null
                && order.PickupLatitude != null
                && order.PickupLongitude != null)
            .ToArrayAsync(cancellationToken);

        entities = entities.OrderBy(order => order.CreatedAt).ToArray();

        var orders = new List<Order>(entities.Length);
        foreach (var entity in entities)
        {
            orders.Add(await ToModelAsync(entity, cancellationToken));
        }

        return orders;
    }

    public async Task<IReadOnlyList<Order>> GetUnassignedOrdersAsync(CancellationToken cancellationToken = default)
    {
        var entities = await dbContext.Orders
            .AsNoTracking()
            .Where(order => order.DriverAssignment == null
                && order.Status != OrderStatuses.Completed
                && order.Status != OrderStatuses.Delivered)
            .ToArrayAsync(cancellationToken);

        var orders = new List<Order>(entities.Length);
        foreach (var entity in entities.OrderBy(e => e.CreatedAt))
        {
            orders.Add(await ToModelAsync(entity, cancellationToken));
        }

        return orders;
    }

    public async Task<Order> CreateAsync(Order order, CancellationToken cancellationToken = default)
    {
        dbContext.Orders.Add(order);
        dbContext.OrderItems.AddRange(order.Items);
        await dbContext.SaveChangesAsync(cancellationToken);
        return order;
    }

    public async Task<Order?> UpdateStatusAsync(
        Guid id,
        string status,
        CancellationToken cancellationToken = default)
    {
        var updated = await dbContext.Orders
            .Where(order => order.Id == id)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(order => order.Status, status),
                cancellationToken);

        return updated == 0 ? null : await GetByIdAsync(id, cancellationToken);
    }

    public async Task<Order?> AssignDriverAsync(
        Guid id,
        DriverAssignment assignment,
        CancellationToken cancellationToken = default)
    {
        var order = await dbContext.Orders.SingleOrDefaultAsync(entity => entity.Id == id, cancellationToken);
        if (order is null)
        {
            return null;
        }

        order = order with { DriverAssignment = assignment };
        dbContext.Orders.Update(order);
        await dbContext.SaveChangesAsync(cancellationToken);

        return await GetByIdAsync(id, cancellationToken);
    }

    // Lets a gleaner claim a waiting request that has not been paid for or made ready yet.
    public async Task<bool> TryClaimAsync(
        Guid id,
        DriverAssignment assignment,
        CancellationToken cancellationToken = default)
    {
        var updated = await dbContext.Orders
            .Where(order => order.Id == id
                && order.DriverAssignment == null
                && order.Status != OrderStatuses.Completed
                && order.Status != OrderStatuses.Delivered)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(order => order.Status, OrderStatuses.AssignedToDriver),
                cancellationToken);

        if (updated != 1)
        {
            return false;
        }

        var order = await dbContext.Orders.SingleAsync(entity => entity.Id == id, cancellationToken);
        order.DriverAssignment = assignment;
        await dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> TryAssignDriverAsync(
        Guid id,
        DriverAssignment assignment,
        CancellationToken cancellationToken = default)
    {
        var updated = await dbContext.Orders
            .Where(order => order.Id == id
                && order.Status == OrderStatuses.ReadyForPickup
                && order.DriverAssignment == null)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(order => order.Status, OrderStatuses.AssignedToDriver),
                cancellationToken);

        if (updated != 1)
        {
            return false;
        }

        var order = await dbContext.Orders.SingleAsync(entity => entity.Id == id, cancellationToken);
        order.DriverAssignment = assignment;
        order.Status = OrderStatuses.InTransit;
        await dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<Order?> UpdatePaymentStatusAsync(
        Guid id,
        string paymentStatus,
        CancellationToken cancellationToken = default)
    {
        var updated = await dbContext.Orders
            .Where(order => order.Id == id)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(order => order.PaymentStatus, paymentStatus),
                cancellationToken);

        return updated == 0 ? null : await GetByIdAsync(id, cancellationToken);
    }

    private async Task<Order> ToModelAsync(Order entity, CancellationToken cancellationToken)
    {
        var items = await dbContext.OrderItems
            .AsNoTracking()
            .Where(item => item.OrderId == entity.Id)
            .ToArrayAsync(cancellationToken);

        return entity with { Items = items };
    }
}
