namespace FoodShareUSA.Api.Models;

public sealed record OrderStatusChangedEvent(
    Guid OrderId,
    Guid UserId,
    Guid? DriverId,
    string Status,
    DateTimeOffset ChangedAt);

public sealed record DriverLocationUpdatedEvent(
    Guid DriverId,
    Guid OrderId,
    double Latitude,
    double Longitude,
    DateTimeOffset Timestamp);

public sealed record UpdateDriverLocationRequest(
    Guid OrderId,
    double Latitude,
    double Longitude);

public sealed record DriverAvailabilityCheckInRequest(double Latitude, double Longitude);

public sealed record DriverOfferResponseRequest(bool Accept);
