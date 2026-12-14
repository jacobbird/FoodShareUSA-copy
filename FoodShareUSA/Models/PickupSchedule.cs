namespace FoodShareUSA.Models;

public sealed record PickupSchedule(
    Guid Id,
    string Frequency,
    string Weekday,
    DateTime StartDate,
    TimeSpan DeliveryTime,
    Restaurant Restaurant);
