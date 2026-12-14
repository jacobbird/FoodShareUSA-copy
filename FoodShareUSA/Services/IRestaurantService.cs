using FoodShareUSA.Models;
using RestaurantMenuItem = FoodShareUSA.Models.MenuItem;

namespace FoodShareUSA.Services;

public interface IRestaurantService
{
    Task<IReadOnlyList<Restaurant>> GetRestaurants(CancellationToken cancellationToken = default);

    Task<Restaurant?> GetRestaurant(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<RestaurantMenuItem>> GetMenu(Guid restaurantId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Restaurant>> GetRestaurantsAsync(CancellationToken cancellationToken = default);

    Task<Restaurant?> GetRestaurantAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<RestaurantMenuItem>> GetMenuAsync(Guid restaurantId, CancellationToken cancellationToken = default);

    Task<Restaurant?> GetMyRestaurantAsync(CancellationToken cancellationToken = default);

    Task<Restaurant> SaveMyRestaurantAsync(Restaurant restaurant, CancellationToken cancellationToken = default);

    Task DeleteMyRestaurantAsync(CancellationToken cancellationToken = default);

    Task<Order?> GetOrderAsync(Guid id, CancellationToken cancellationToken = default);

    Task<Order> CreateOrderAsync(Order order, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Order>> GetOrdersForUserAsync(Guid userId, CancellationToken cancellationToken = default);

    Task<Order?> UpdateOrderStatusAsync(Guid id, string status, CancellationToken cancellationToken = default);
}
