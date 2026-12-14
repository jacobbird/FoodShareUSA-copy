using FoodShareUSA.Api.Data;
using FoodShareUSA.Api.Models;
using FoodShareUSA.Api.Repositories;
using FoodShareUSA.Api.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace FoodShareUSA.Tests;

public sealed class OrderServiceTests : IAsyncLifetime
{
    private SqliteConnection connection = null!;
    private AppDbContext dbContext = null!;
    private OrderService service = null!;

    public async Task InitializeAsync()
    {
        connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;
        dbContext = new AppDbContext(options);
        await dbContext.Database.EnsureCreatedAsync();
        service = new OrderService(new OrderRepository(dbContext));
    }

    public async Task DisposeAsync()
    {
        await dbContext.DisposeAsync();
        await connection.DisposeAsync();
    }

    [Fact]
    public async Task CreateAsync_PersistsOrderAndItems()
    {
        var order = CreateOrder(total: 15m);

        var created = await service.CreateAsync(order);
        var loaded = await service.GetByIdAsync(order.Id);

        Assert.Equal(order.Id, created.Id);
        Assert.NotNull(loaded);
        Assert.Single(loaded.Items);
        Assert.Equal(15m, loaded.TotalPrice);
    }

    [Fact]
    public async Task CreateAsync_RejectsMismatchedTotal()
    {
        var order = CreateOrder(total: 14.99m);

        var exception = await Assert.ThrowsAsync<OrderValidationException>(() => service.CreateAsync(order));

        Assert.Contains("does not match item total", exception.Message);
    }

    [Fact]
    public async Task CreateAsync_RejectsInvalidQuantity()
    {
        var order = CreateOrder(total: 0m, quantity: 0);

        await Assert.ThrowsAsync<OrderValidationException>(() => service.CreateAsync(order));
    }

    [Fact]
    public async Task UpdateStatusAsync_UpdatesPersistedOrder()
    {
        var order = await service.CreateAsync(CreateOrder(total: 15m));

        await service.UpdateStatusAsync(order.Id, OrderStatuses.AcceptedByRestaurant);
        var updated = await service.UpdateStatusAsync(order.Id, OrderStatuses.ReadyForPickup);

        Assert.NotNull(updated);
        Assert.Equal(OrderStatuses.ReadyForPickup, updated.Status);
        Assert.Equal(OrderStatuses.ReadyForPickup, (await service.GetByIdAsync(order.Id))!.Status);
    }

    private static Order CreateOrder(decimal total, int quantity = 1)
    {
        var orderId = Guid.NewGuid();
        var item = new OrderItem(
            Guid.NewGuid(),
            orderId,
            Guid.NewGuid(),
            Guid.NewGuid(),
            "Community Kitchen",
            "Meal",
            15m,
            quantity);

        return new Order(
            orderId,
            Guid.NewGuid(),
            [item],
            "Created",
            DateTimeOffset.UtcNow,
            total);
    }
}


