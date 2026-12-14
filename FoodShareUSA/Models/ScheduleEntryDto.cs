namespace FoodShareUSA.Models;

public sealed record ScheduleEntryDto(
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
    public string DaysText => Frequency == "Weekly" ? string.Join(", ", Days) : "Every day";

    public string TimeText => DateTime.Today.Add(DeliveryTime).ToString("t");

    public string Summary => $"{Frequency}: {DaysText} at {TimeText}";

    public bool OccursOn(DateTime date) =>
        date.Date >= StartDate.Date && (Frequency != "Weekly" || Days.Contains(date.DayOfWeek.ToString()));

    // The generated schedule: the next few pickups, soonest first.
    public IReadOnlyList<DateTime> Upcoming(int count = 5)
    {
        var results = new List<DateTime>();
        for (var offset = 0; offset < 60 && results.Count < count; offset++)
        {
            var date = DateTime.Today.AddDays(offset);
            if (OccursOn(date) && date.Add(DeliveryTime) >= DateTime.Now)
            {
                results.Add(date.Add(DeliveryTime));
            }
        }

        return results;
    }

    public string UpcomingText
    {
        get
        {
            var upcoming = Upcoming();
            return upcoming.Count == 0
                ? "No upcoming pickups."
                : "Upcoming:" + Environment.NewLine + string.Join(Environment.NewLine, upcoming.Select(time => time.ToString("ddd MMM d, h:mm tt")));
        }
    }
}