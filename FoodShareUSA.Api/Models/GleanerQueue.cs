namespace FoodShareUSA.Api.Models;

public sealed record GleanerQueueStatus(
    Guid OrderId,
    string Crew,
    int Position,
    int CrewQueueLength,
    bool IsWaiting,
    string OrderStatus);

public static class GleanerCrews
{
    public static readonly IReadOnlyList<string> Names =
    [
        "Gleaner Crew A",
        "Gleaner Crew B",
        "Gleaner Crew C"
    ];

    public const string NoCrew = "No crew yet";

    public static string CrewFor(Guid orderId) => CrewFor(orderId, Names);

    // The crew is derived from the order id so an order keeps the same crew while the set of crews is unchanged.
    public static string CrewFor(Guid orderId, IReadOnlyList<string> crewNames) =>
        crewNames.Count == 0
            ? NoCrew
            : crewNames[(int)(BitConverter.ToUInt32(orderId.ToByteArray(), 0) % (uint)crewNames.Count)];

    public static GleanerQueueStatus GetStatus(Order order, IReadOnlyList<Order> waitingOrders) =>
        GetStatus(order, waitingOrders, Names);

    // waitingOrders must be the orders still waiting for pickup, oldest first.
    public static GleanerQueueStatus GetStatus(Order order, IReadOnlyList<Order> waitingOrders, IReadOnlyList<string> crewNames)
    {
        var crew = CrewFor(order.Id, crewNames);
        var crewLine = waitingOrders.Where(waiting => CrewFor(waiting.Id, crewNames) == crew).ToArray();
        var index = Array.FindIndex(crewLine, waiting => waiting.Id == order.Id);

        return index < 0
            ? new GleanerQueueStatus(order.Id, crew, 0, crewLine.Length, false, order.Status)
            : new GleanerQueueStatus(order.Id, crew, index + 1, crewLine.Length, true, order.Status);
    }
}
