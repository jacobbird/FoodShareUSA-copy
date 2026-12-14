using FoodShareUSA.Api.Models;
using FoodShareUSA.Api.Repositories;

namespace FoodShareUSA.Api.Services;

public interface IDriverLocationService
{
    Task AddAsync(
        Guid driverId,
        Guid orderId,
        double latitude,
        double longitude,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<DriverLocation>> GetRecentByDriverAsync(
        Guid driverId,
        int take,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<DriverLocation>> GetRecentByOrderAsync(
        Guid orderId,
        int take,
        CancellationToken cancellationToken = default);
}

public sealed class DriverLocationService(IDriverLocationRepository repository) : IDriverLocationService
{
    public Task AddAsync(
        Guid driverId,
        Guid orderId,
        double latitude,
        double longitude,
        CancellationToken cancellationToken = default)
    {
        var location = new DriverLocation
        {
            Id = Guid.NewGuid(),
            DriverId = driverId,
            OrderId = orderId,
            Latitude = latitude,
            Longitude = longitude,
            Timestamp = DateTimeOffset.UtcNow
        };

        return repository.AddAsync(location, cancellationToken);
    }

    public Task<IReadOnlyList<DriverLocation>> GetRecentByDriverAsync(
        Guid driverId,
        int take,
        CancellationToken cancellationToken = default)
        => repository.GetRecentByDriverAsync(driverId, take, cancellationToken);

    public Task<IReadOnlyList<DriverLocation>> GetRecentByOrderAsync(
        Guid orderId,
        int take,
        CancellationToken cancellationToken = default)
        => repository.GetRecentByOrderAsync(orderId, take, cancellationToken);
}
