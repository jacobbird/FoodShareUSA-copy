namespace FoodShareUSA.Api.Models;

public sealed record DriverOffer
{
    public Guid Id { get; init; }

    public Guid OrderId { get; init; }

    public Guid DriverId { get; init; }

    public DateTimeOffset OfferedAt { get; init; }

    public string Status { get; set; } = DriverOfferStatuses.Pending;
}

public static class DriverOfferStatuses
{
    public const string Pending = "Pending";
    public const string Declined = "Declined";
    public const string Expired = "Expired";
    public const string Accepted = "Accepted";
}