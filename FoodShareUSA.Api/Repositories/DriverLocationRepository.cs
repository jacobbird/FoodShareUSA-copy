using FoodShareUSA.Api.Data;
using FoodShareUSA.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace FoodShareUSA.Api.Repositories;

public interface IDriverLocationRepository
{
    Task AddAsync(DriverLocation location, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<DriverLocation>> GetRecentByDriverAsync(
        Guid driverId,
        int take,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<DriverLocation>> GetRecentByOrderAsync(
        Guid orderId,
        int take,
        CancellationToken cancellationToken = default);
}

public sealed class DriverLocationRepository(AppDbContext dbContext) : IDriverLocationRepository
{
    public async Task AddAsync(DriverLocation location, CancellationToken cancellationToken = default)
    {
        dbContext.DriverLocations.Add(location);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<DriverLocation>> GetRecentByDriverAsync(
        Guid driverId,
        int take,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.DriverLocations
            .AsNoTracking()
            .Where(location => location.DriverId == driverId)
            .OrderByDescending(location => location.Timestamp)
            .Take(take)
            .ToArrayAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<DriverLocation>> GetRecentByOrderAsync(
        Guid orderId,
        int take,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.DriverLocations
            .AsNoTracking()
            .Where(location => location.OrderId == orderId)
            .OrderByDescending(location => location.Timestamp)
            .Take(take)
            .ToArrayAsync(cancellationToken);
    }
}
