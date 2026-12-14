using FoodShareUSA.Api.Data;
using FoodShareUSA.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace FoodShareUSA.Api.Services;

public sealed class OrderStore(AppDbContext dbContext)
{
    public async Task<Order?> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await dbContext.Orders
            .AsNoTracking()
            .SingleOrDefaultAsync(order => order.Id == id, cancellationToken);

        return entity is null ? null : await ToModelAsync(entity, cancellationToken);
    }

    public async Task<IReadOnlyList<Order>> GetForUserAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var entities = await dbContext.Orders
            .AsNoTracking()
            .Where(order => order.UserId == userId)
            .OrderByDescending(order => order.CreatedAt)
            .ToArrayAsync(cancellationToken);

        var orders = new List<Order>(entities.Length);
        foreach (var entity in entities)
        {
            orders.Add(await ToModelAsync(entity, cancellationToken));
        }

        return orders;
    }

    public async Task<Order> AddAsync(Order order, CancellationToken cancellationToken = default)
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

        return updated == 0 ? null : await GetAsync(id, cancellationToken);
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

        return updated == 0 ? null : await GetAsync(id, cancellationToken);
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