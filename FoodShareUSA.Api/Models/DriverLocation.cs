namespace FoodShareUSA.Api.Models;

public sealed record DriverLocation
{
    public Guid Id { get; init; }

    public Guid DriverId { get; init; }

    public Guid OrderId { get; init; }

    public double Latitude { get; init; }

    public double Longitude { get; init; }

    public DateTimeOffset Timestamp { get; init; }
}
