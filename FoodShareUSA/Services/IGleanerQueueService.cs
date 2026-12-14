using FoodShareUSA.Models;

namespace FoodShareUSA.Services;

public interface IGleanerQueueService
{
    Task<GleanerQueueStatus?> GetStatusAsync(Guid orderId, CancellationToken cancellationToken = default);
}
