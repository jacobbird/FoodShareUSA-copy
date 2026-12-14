using FoodShareUSA.Api.Data;
using FoodShareUSA.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace FoodShareUSA.Api.Services;

public sealed class RestaurantCatalogService(AppDbContext dbContext)
{
    public Task<List<RestaurantCatalog>> GetRestaurantsAsync(CancellationToken cancellationToken = default) =>
        dbContext.Restaurants.AsNoTracking().OrderBy(item => item.Name).ToListAsync(cancellationToken);

    public Task<RestaurantCatalog?> GetRestaurantAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.Restaurants.AsNoTracking().SingleOrDefaultAsync(item => item.Id == id, cancellationToken);

    public Task<RestaurantCatalog?> GetMyRestaurantAsync(Guid ownerId, CancellationToken cancellationToken = default) =>
        dbContext.Restaurants.AsNoTracking().SingleOrDefaultAsync(item => item.Id == ownerId, cancellationToken);

    public async Task<RestaurantCatalog> UpsertMyRestaurantAsync(
        Guid ownerId,
        RestaurantCatalogUpdate update,
        CancellationToken cancellationToken = default)
    {
        var restaurant = await dbContext.Restaurants.FindAsync([ownerId], cancellationToken);
        if (restaurant is null)
        {
            restaurant = new RestaurantCatalog { Id = ownerId };
            dbContext.Restaurants.Add(restaurant);
        }

        dbContext.Entry(restaurant).CurrentValues.SetValues(update with { Id = ownerId });
        await dbContext.SaveChangesAsync(cancellationToken);
        return restaurant;
    }

    public async Task<bool> DeleteMyRestaurantAsync(Guid ownerId, CancellationToken cancellationToken = default)
    {
        var restaurant = await dbContext.Restaurants.FindAsync([ownerId], cancellationToken);
        if (restaurant is null)
        {
            return false;
        }

        var menuItems = await dbContext.MenuItems.Where(item => item.RestaurantId == ownerId).ToListAsync(cancellationToken);
        dbContext.MenuItems.RemoveRange(menuItems);
        dbContext.Restaurants.Remove(restaurant);
        await dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    public Task<List<MenuCatalogItem>> GetMenuAsync(Guid restaurantId, CancellationToken cancellationToken = default) =>
        dbContext.MenuItems.AsNoTracking().Where(item => item.RestaurantId == restaurantId)
            .OrderBy(item => item.Name).ToListAsync(cancellationToken);
}
