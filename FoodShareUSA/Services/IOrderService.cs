using FoodShareUSA.Models;

namespace FoodShareUSA.Services;

public interface IOrderService
{
    Task<Order> CreateOrderAsync(Order order, CancellationToken cancellationToken = default);
}
