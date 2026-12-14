namespace FoodShareUSA.Api.Models;

public sealed class PickupScheduleRecord
{
    public Guid Id { get; set; }

    public Guid OwnerId { get; set; }

    public Guid RestaurantId { get; set; }

    public string RestaurantName { get; set; } = string.Empty;

    public string RestaurantAddress { get; set; } = string.Empty;

    public string Frequency { get; set; } = "Daily";

    // Comma-separated weekday names in week order; every day for a daily schedule.
    public string Days { get; set; } = string.Empty;

    public DateTime StartDate { get; set; }

    public TimeSpan DeliveryTime { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
}

public sealed record ScheduleRequest(
    Guid RestaurantId,
    string? RestaurantName,
    string? RestaurantAddress,
    string? Frequency,
    IReadOnlyList<string>? Days,
    DateTime StartDate,
    TimeSpan DeliveryTime);

public sealed record ScheduleDto(
    Guid Id,
    Guid OwnerId,
    Guid RestaurantId,
    string RestaurantName,
    string RestaurantAddress,
    string Frequency,
    IReadOnlyList<string> Days,
    DateTime StartDate,
    TimeSpan DeliveryTime,
    DateTimeOffset CreatedAt)
{
    public static readonly string[] WeekDays = ["Sunday", "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday"];

    public static ScheduleDto From(PickupScheduleRecord record) => new(
        record.Id,
        record.OwnerId,
        record.RestaurantId,
        record.RestaurantName,
        record.RestaurantAddress,
        record.Frequency,
        record.Days.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries),
        record.StartDate,
        record.DeliveryTime,
        record.CreatedAt);
}