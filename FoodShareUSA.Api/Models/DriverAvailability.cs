namespace FoodShareUSA.Api.Models;

public sealed record DriverAvailability
{
    public Guid DriverId { get; init; }

    public double Latitude { get; init; }

    public double Longitude { get; init; }

    public DateTimeOffset UpdatedAt { get; init; }
}