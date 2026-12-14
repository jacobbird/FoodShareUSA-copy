using FoodShareUSA.Api.Models;

namespace FoodShareUSA.Api.Repositories;

public interface IOrderRepository
{
    Task<Order?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Order>> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Order>> GetUnassignedReadyForPickupAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Order>> GetUnassignedOrdersAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Order>> GetByRestaurantIdAsync(Guid restaurantId, CancellationToken cancellationToken = default, DateTimeOffset? from = null, DateTimeOffset? to = null);

    Task<IReadOnlyList<Order>> GetByDriverIdAsync(Guid driverId, CancellationToken cancellationToken = default);

    Task<IReadOnlySet<Guid>> GetBusyDriverIdsAsync(CancellationToken cancellationToken = default);

    Task<Order> CreateAsync(Order order, CancellationToken cancellationToken = default);

    Task<Order?> UpdateStatusAsync(Guid id, string status, CancellationToken cancellationToken = default);

    Task<Order?> AssignDriverAsync(Guid id, DriverAssignment assignment, CancellationToken cancellationToken = default);

    Task<bool> TryClaimAsync(Guid id, DriverAssignment assignment, CancellationToken cancellationToken = default);

    Task<bool> TryAssignDriverAsync(Guid id, DriverAssignment assignment, CancellationToken cancellationToken = default);

    Task<Order?> UpdatePaymentStatusAsync(Guid id, string paymentStatus, CancellationToken cancellationToken = default);
}
