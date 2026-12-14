using FoodShareUSA.Api.Data;
using FoodShareUSA.Api.Models;
using FoodShareUSA.Api.Repositories;
using FoodShareUSA.Api.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace FoodShareUSA.Tests;

public sealed class DriverMatchingServiceTests : IAsyncLifetime
{
    private SqliteConnection connection = null!;
    private AppDbContext dbContext = null!;
    private OrderRepository orderRepository = null!;
    private DriverAvailabilityRepository availabilityRepository = null!;
    private DriverOfferRepository offerRepository = null!;

    public async Task InitializeAsync()
    {
        connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;
        dbContext = new AppDbContext(options);
        await dbContext.Database.EnsureCreatedAsync();
        orderRepository = new OrderRepository(dbContext);
        availabilityRepository = new DriverAvailabilityRepository(dbContext);
        offerRepository = new DriverOfferRepository(dbContext);
    }

    public async Task DisposeAsync()
    {
        await dbContext.DisposeAsync();
        await connection.DisposeAsync();
    }

    [Fact]
    public async Task MatchReadyOrdersAsync_AssignsNearestAvailableDriver()
    {
        var order = await CreateReadyOrderAsync(40, -74);
        var nearestDriverId = Guid.NewGuid();
        await CheckInAsync(Guid.NewGuid(), 40.1, -74);
        await CheckInAsync(nearestDriverId, 40.001, -74);
        var service = CreateMatchingService();

        await service.MatchReadyOrdersAsync();

        var assigned = await orderRepository.GetByIdAsync(order.Id);
        Assert.Null(assigned!.DriverAssignment);
        var offers = await offerRepository.GetPendingByDriverAsync(nearestDriverId);
        Assert.Contains(offers, offer => offer.OrderId == order.Id);
    }

    [Fact]
    public async Task MatchReadyOrdersAsync_LeavesOrderUnassignedWithoutFreshDriver()
    {
        var order = await CreateReadyOrderAsync(40, -74);
        await CheckInAsync(Guid.NewGuid(), 40, -74, DateTimeOffset.UtcNow.AddMinutes(-10));
        var service = CreateMatchingService();

        await service.MatchReadyOrdersAsync();

        var unchanged = await orderRepository.GetByIdAsync(order.Id);
        Assert.Null(unchanged!.DriverAssignment);
        Assert.Equal(OrderStatuses.ReadyForPickup, unchanged.Status);
    }

    private DriverMatchingService CreateMatchingService()
    {
        var orderService = new OrderService(orderRepository);
        return new DriverMatchingService(orderRepository, availabilityRepository, offerRepository, orderService, new NullOrderEventsService());
    }

    private async Task<Order> CreateReadyOrderAsync(double latitude, double longitude)
    {
        var orderId = Guid.NewGuid();
        var item = new OrderItem(Guid.NewGuid(), orderId, Guid.NewGuid(), Guid.NewGuid(), "Kitchen", "Meal", 10, 1);
        var order = new Order(
            orderId,
            Guid.NewGuid(),
            [item],
            OrderStatuses.ReadyForPickup,
            DateTimeOffset.UtcNow,
            10,
            pickupLatitude: latitude,
            pickupLongitude: longitude);
        return await orderRepository.CreateAsync(order);
    }

    private Task CheckInAsync(
        Guid driverId,
        double latitude,
        double longitude,
        DateTimeOffset? updatedAt = null) =>
        availabilityRepository.CheckInAsync(new DriverAvailability
        {
            DriverId = driverId,
            Latitude = latitude,
            Longitude = longitude,
            UpdatedAt = updatedAt ?? DateTimeOffset.UtcNow
        });

    private sealed class NullOrderEventsService : IOrderEventsService
    {
        public Task BroadcastOrderStatusAsync(Order order, CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task BroadcastDriverLocationAsync(Guid driverId, Guid orderId, double latitude, double longitude, CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task BroadcastDriverOfferAsync(Guid driverId, Order order, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }
}