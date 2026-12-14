using FoodShareUSA.Api.Models;

namespace FoodShareUSA.Tests;

public sealed class MinimalOrderTests
{
    [Fact]
    public void MinimalOrder_StoresStatusAndCreatedAt()
    {
        var createdAt = new DateTime(2026, 1, 15, 10, 30, 0, DateTimeKind.Utc);
        var order = new MinimalOrder
        {
            Id = 42,
            PublicId = Guid.NewGuid(),
            CustomerId = 7,
            Total = 19.95m,
            Status = "Created",
            CreatedAt = createdAt
        };

        Assert.Equal("Created", order.Status);
        Assert.Equal(createdAt, order.CreatedAt);
    }

    [Fact]
    public void MinimalOrder_InitializesItemsCollection()
    {
        var order = new MinimalOrder();

        Assert.NotNull(order.Items);
        Assert.Empty(order.Items);
    }
}
