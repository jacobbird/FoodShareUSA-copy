using FoodShareUSA.Api.Models;
using FoodShareUSA.Api.Repositories;

namespace FoodShareUSA.Api.Services;

public interface IDriverMatchingService
{
    Task MatchReadyOrdersAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Order>> GetDriverOffersAsync(Guid driverId, CancellationToken cancellationToken = default);

    Task<bool> RespondToOfferAsync(Guid orderId, Guid driverId, bool accept, CancellationToken cancellationToken = default);
}

public sealed class DriverMatchingService(
    IOrderRepository orderRepository,
    IDriverAvailabilityRepository availabilityRepository,
    IDriverOfferRepository offerRepository,
    IOrderService orderService,
    IOrderEventsService orderEventsService) : IDriverMatchingService
{
    private static readonly TimeSpan AvailabilityWindow = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan OfferWindow = TimeSpan.FromMinutes(2);

    public async Task MatchReadyOrdersAsync(CancellationToken cancellationToken = default)
    {
        var orders = await orderRepository.GetUnassignedReadyForPickupAsync(cancellationToken);
        if (orders.Count == 0)
        {
            return;
        }

        var drivers = await availabilityRepository.GetRecentlyAvailableAsync(
            DateTimeOffset.UtcNow - AvailabilityWindow,
            cancellationToken);
        var busyDriverIds = (await orderRepository.GetBusyDriverIdsAsync(cancellationToken)).ToHashSet();

        foreach (var order in orders)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var pendingOffer = await offerRepository.GetPendingByOrderAsync(order.Id, cancellationToken);
            if (pendingOffer is not null)
            {
                if (pendingOffer.OfferedAt > DateTimeOffset.UtcNow - OfferWindow)
                {
                    continue;
                }

                await offerRepository.RespondAsync(
                    order.Id,
                    pendingOffer.DriverId,
                    DriverOfferStatuses.Expired,
                    cancellationToken);
            }

            if (order.PickupLatitude is not double pickupLatitude || order.PickupLongitude is not double pickupLongitude)
            {
                continue;
            }

            var declinedDriverIds = await offerRepository.GetDeclinedDriverIdsAsync(order.Id, cancellationToken);
            var nearestFirst = drivers
                .Where(driver => !busyDriverIds.Contains(driver.DriverId) && !declinedDriverIds.Contains(driver.DriverId))
                .Select(driver => new
                {
                    Driver = driver,
                    Distance = DistanceInMeters(pickupLatitude, pickupLongitude, driver.Latitude, driver.Longitude)
                })
                .OrderBy(candidate => candidate.Distance)
                .ToArray();

            foreach (var candidate in nearestFirst)
            {
                if (await offerRepository.HasPendingOfferForDriverAsync(candidate.Driver.DriverId, cancellationToken))
                {
                    continue;
                }

                var offer = new DriverOffer
                {
                    Id = Guid.NewGuid(),
                    OrderId = order.Id,
                    DriverId = candidate.Driver.DriverId,
                    OfferedAt = DateTimeOffset.UtcNow
                };

                if (await offerRepository.TryCreateAsync(offer, cancellationToken))
                {
                    busyDriverIds.Add(candidate.Driver.DriverId);
                    await orderEventsService.BroadcastDriverOfferAsync(candidate.Driver.DriverId, order, cancellationToken);
                    break;
                }
            }
        }
    }

    public async Task<IReadOnlyList<Order>> GetDriverOffersAsync(
        Guid driverId,
        CancellationToken cancellationToken = default)
    {
        var offers = await offerRepository.GetPendingByDriverAsync(driverId, cancellationToken);
        var orders = new List<Order>(offers.Count);
        foreach (var offer in offers)
        {
            var order = await orderRepository.GetByIdAsync(offer.OrderId, cancellationToken);
            if (order is not null)
            {
                orders.Add(order);
            }
        }

        return orders;
    }

    public async Task<bool> RespondToOfferAsync(
        Guid orderId,
        Guid driverId,
        bool accept,
        CancellationToken cancellationToken = default)
    {
        var offer = await offerRepository.GetPendingByOrderAsync(orderId, cancellationToken);
        if (offer is null || offer.DriverId != driverId || offer.OfferedAt <= DateTimeOffset.UtcNow - OfferWindow)
        {
            return false;
        }

        var status = accept ? DriverOfferStatuses.Accepted : DriverOfferStatuses.Declined;
        if (!await offerRepository.RespondAsync(orderId, driverId, status, cancellationToken))
        {
            return false;
        }

        if (!accept)
        {
            return true;
        }

        try
        {
            await orderService.AssignDriverAsync(orderId, driverId, cancellationToken);
            return true;
        }
        catch (OrderValidationException)
        {
            return false;
        }
    }

    private static double DistanceInMeters(double latitude1, double longitude1, double latitude2, double longitude2)
    {
        const double earthRadiusMeters = 6_371_000;
        var latitudeDelta = DegreesToRadians(latitude2 - latitude1);
        var longitudeDelta = DegreesToRadians(longitude2 - longitude1);
        var value = Math.Pow(Math.Sin(latitudeDelta / 2), 2)
            + Math.Cos(DegreesToRadians(latitude1))
            * Math.Cos(DegreesToRadians(latitude2))
            * Math.Pow(Math.Sin(longitudeDelta / 2), 2);

        return earthRadiusMeters * 2 * Math.Atan2(Math.Sqrt(value), Math.Sqrt(1 - value));
    }

    private static double DegreesToRadians(double degrees) => degrees * Math.PI / 180;
}