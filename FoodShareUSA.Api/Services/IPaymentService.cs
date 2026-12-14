using FoodShareUSA.Api.Models;

namespace FoodShareUSA.Api.Services;

public interface IPaymentService
{
    Task<PaymentResult?> GetByIdempotencyKeyAsync(
        string idempotencyKey,
        CancellationToken cancellationToken = default);

    Task<PaymentResult> ProcessStubAsync(
        Guid orderId,
        string idempotencyKey,
        CancellationToken cancellationToken = default);
}
