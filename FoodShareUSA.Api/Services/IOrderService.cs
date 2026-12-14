using FoodShareUSA.Api.Models;

namespace FoodShareUSA.Api.Services;

public interface IOrderService
{
    Task<Order> CreateAsync(Order order, CancellationToken cancellationToken = default);

    Task<Order?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Order>> GetWaitingOrdersAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Order>> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Order>> GetByRestaurantIdAsync(Guid restaurantId, CancellationToken cancellationToken = default, DateTimeOffset? from = null, DateTimeOffset? to = null);

    Task<IReadOnlyList<Order>> GetByDriverIdAsync(Guid driverId, CancellationToken cancellationToken = default);

    Task<Order?> UpdateStatusAsync(Guid id, string status, CancellationToken cancellationToken = default);

    Task<Order?> ClaimWaitingOrderAsync(Guid id, Guid driverId, CancellationToken cancellationToken = default);

    Task<Order?> AssignDriverAsync(Guid id, Guid driverId, CancellationToken cancellationToken = default);

    Task<Order?> CompleteByDriverAsync(Guid id, Guid driverId, CancellationToken cancellationToken = default);

    Task<Order?> UpdatePaymentStatusAsync(Guid id, string paymentStatus, CancellationToken cancellationToken = default);
}
