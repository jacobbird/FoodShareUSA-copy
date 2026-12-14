namespace FoodShareUSA.Models;

public sealed record GleanerQueueStatus(
    Guid OrderId,
    string Crew,
    int Position,
    int CrewQueueLength,
    bool IsWaiting,
    string OrderStatus);

public sealed record DonorWaitingSnapshot(
    Guid OrderId,
    Restaurant? Donor,
    string DonorName,
    IReadOnlyList<CartItem> Items,
    decimal TotalPrice,
    decimal TotalWeight,
    int ItemCount,
    DateTimeOffset PlacedAt);
