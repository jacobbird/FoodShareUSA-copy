namespace FoodShareUSA.Api.Models;

public sealed class PaymentRecord
{
    private PaymentRecord()
    {
    }

    public PaymentRecord(
        string idempotencyKey,
        Guid paymentId,
        Guid orderId,
        string status,
        string paymentMethod,
        DateTimeOffset processedAt)
    {
        IdempotencyKey = idempotencyKey;
        PaymentId = paymentId;
        OrderId = orderId;
        Status = status;
        PaymentMethod = paymentMethod;
        ProcessedAt = processedAt;
    }

    public string IdempotencyKey { get; private set; } = string.Empty;
    public Guid PaymentId { get; private set; }
    public Guid OrderId { get; private set; }
    public string Status { get; private set; } = string.Empty;
    public string PaymentMethod { get; private set; } = string.Empty;
    public DateTimeOffset ProcessedAt { get; private set; }

    public PaymentResult ToResult() => new(
        PaymentId,
        OrderId,
        Status,
        PaymentMethod,
        ProcessedAt);
}
