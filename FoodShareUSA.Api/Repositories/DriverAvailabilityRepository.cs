using FoodShareUSA.Api.Data;
using FoodShareUSA.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace FoodShareUSA.Api.Repositories;

public interface IDriverAvailabilityRepository
{
    Task CheckInAsync(DriverAvailability availability, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<DriverAvailability>> GetRecentlyAvailableAsync(
        DateTimeOffset updatedSince,
        CancellationToken cancellationToken = default);
}

public interface IDriverOfferRepository
{
    Task<IReadOnlyList<DriverOffer>> GetPendingByDriverAsync(Guid driverId, CancellationToken cancellationToken = default);

    Task<DriverOffer?> GetPendingByOrderAsync(Guid orderId, CancellationToken cancellationToken = default);

    Task<bool> TryCreateAsync(DriverOffer offer, CancellationToken cancellationToken = default);

    Task<bool> RespondAsync(Guid orderId, Guid driverId, string status, CancellationToken cancellationToken = default);

    Task<IReadOnlySet<Guid>> GetDeclinedDriverIdsAsync(Guid orderId, CancellationToken cancellationToken = default);

    Task<bool> HasPendingOfferForDriverAsync(Guid driverId, CancellationToken cancellationToken = default);
}

public sealed class DriverAvailabilityRepository(AppDbContext dbContext) : IDriverAvailabilityRepository
{
    public async Task CheckInAsync(DriverAvailability availability, CancellationToken cancellationToken = default)
    {
        var existing = await dbContext.DriverAvailability
            .SingleOrDefaultAsync(item => item.DriverId == availability.DriverId, cancellationToken);

        if (existing is null)
        {
            dbContext.DriverAvailability.Add(availability);
        }
        else
        {
            dbContext.Entry(existing).CurrentValues.SetValues(availability);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<DriverAvailability>> GetRecentlyAvailableAsync(
        DateTimeOffset updatedSince,
        CancellationToken cancellationToken = default)
    {
        var records = await dbContext.DriverAvailability
            .AsNoTracking()
            .ToArrayAsync(cancellationToken);

        return records.Where(item => item.UpdatedAt >= updatedSince).ToArray();
    }
}

public sealed class DriverOfferRepository(AppDbContext dbContext) : IDriverOfferRepository
{
    public async Task<IReadOnlyList<DriverOffer>> GetPendingByDriverAsync(
        Guid driverId,
        CancellationToken cancellationToken = default)
    {
        var offers = await dbContext.DriverOffers
            .AsNoTracking()
            .Where(offer => offer.DriverId == driverId && offer.Status == DriverOfferStatuses.Pending)
            .ToArrayAsync(cancellationToken);

        return offers.OrderByDescending(offer => offer.OfferedAt).ToArray();
    }

    public Task<DriverOffer?> GetPendingByOrderAsync(Guid orderId, CancellationToken cancellationToken = default) =>
        dbContext.DriverOffers
            .AsNoTracking()
            .SingleOrDefaultAsync(offer => offer.OrderId == orderId && offer.Status == DriverOfferStatuses.Pending, cancellationToken);

    public async Task<bool> TryCreateAsync(DriverOffer offer, CancellationToken cancellationToken = default)
    {
        dbContext.DriverOffers.Add(offer);
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException)
        {
            dbContext.Entry(offer).State = EntityState.Detached;
            return false;
        }
    }

    public async Task<bool> RespondAsync(
        Guid orderId,
        Guid driverId,
        string status,
        CancellationToken cancellationToken = default)
    {
        var updated = await dbContext.DriverOffers
            .Where(offer => offer.OrderId == orderId
                && offer.DriverId == driverId
                && offer.Status == DriverOfferStatuses.Pending)
            .ExecuteUpdateAsync(setters => setters.SetProperty(offer => offer.Status, status), cancellationToken);
        return updated == 1;
    }

    public async Task<IReadOnlySet<Guid>> GetDeclinedDriverIdsAsync(
        Guid orderId,
        CancellationToken cancellationToken = default)
    {
        var driverIds = await dbContext.DriverOffers
            .AsNoTracking()
            .Where(offer => offer.OrderId == orderId
                && (offer.Status == DriverOfferStatuses.Declined || offer.Status == DriverOfferStatuses.Expired))
            .Select(offer => offer.DriverId)
            .ToArrayAsync(cancellationToken);
        return driverIds.ToHashSet();
    }

    public Task<bool> HasPendingOfferForDriverAsync(Guid driverId, CancellationToken cancellationToken = default) =>
        dbContext.DriverOffers.AnyAsync(
            offer => offer.DriverId == driverId && offer.Status == DriverOfferStatuses.Pending,
            cancellationToken);
}
