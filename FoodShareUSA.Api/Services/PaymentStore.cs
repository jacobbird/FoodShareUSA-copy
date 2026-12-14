using System.Collections.Concurrent;
using FoodShareUSA.Api.Models;

namespace FoodShareUSA.Api.Services;

public sealed class PaymentStore
{
    private readonly ConcurrentDictionary<string, PaymentResult> payments = new(StringComparer.Ordinal);

    public bool TryGet(string idempotencyKey, out PaymentResult? result)
    {
        return payments.TryGetValue(idempotencyKey, out result);
    }

    public PaymentResult GetOrAdd(string idempotencyKey, Func<PaymentResult> factory)
    {
        return payments.GetOrAdd(idempotencyKey, _ => factory());
    }
}
