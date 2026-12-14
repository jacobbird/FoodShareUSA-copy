using FoodShareUSA.Api.Data;
using FoodShareUSA.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace FoodShareUSA.Api.Services;

public sealed class PaymentService(AppDbContext dbContext) : IPaymentService
{
    public async Task<PaymentResult?> GetByIdempotencyKeyAsync(
        string idempotencyKey,
        CancellationToken cancellationToken = default)
    {
        var record = await dbContext.Payments
            .AsNoTracking()
            .SingleOrDefaultAsync(payment => payment.IdempotencyKey == idempotencyKey, cancellationToken);

        return record?.ToResult();
    }

    public async Task<PaymentResult> ProcessStubAsync(
        Guid orderId,
        string idempotencyKey,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        var existing = await dbContext.Payments
            .SingleOrDefaultAsync(payment => payment.IdempotencyKey == idempotencyKey, cancellationToken);
        if (existing is not null)
        {
            await transaction.CommitAsync(cancellationToken);
            return existing.ToResult();
        }

        var order = await dbContext.Orders
            .SingleOrDefaultAsync(order => order.Id == orderId, cancellationToken)
            ?? throw new InvalidOperationException("The order was not found.");

        var payment = new PaymentRecord(
            idempotencyKey,
            Guid.NewGuid(),
            orderId,
            PaymentStatuses.Authorized,
            "Stub",
            DateTimeOffset.UtcNow);

        order.PaymentStatus = payment.Status;
        dbContext.Payments.Add(payment);
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return payment.ToResult();
    }
}
