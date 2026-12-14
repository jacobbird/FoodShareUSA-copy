using FoodShareUSA.Models;

namespace FoodShareUSA.Tests;

public class ScheduleEntryTests
{
    private static ScheduleEntryDto Entry(string frequency, string[] days, DateTime start) => new(
        Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "Donor", "1 Main St",
        frequency, days, start, new TimeSpan(23, 59, 0), DateTimeOffset.UtcNow);

    [Fact]
    public void Weekly_schedule_repeats_on_the_chosen_day_every_week()
    {
        var start = DateTime.Today;
        var entry = Entry("Weekly", [start.DayOfWeek.ToString()], start);

        var upcoming = entry.Upcoming(5);

        Assert.Equal(5, upcoming.Count);
        Assert.All(upcoming, time => Assert.Equal(start.DayOfWeek, time.DayOfWeek));
        for (var i = 1; i < upcoming.Count; i++)
        {
            Assert.Equal(TimeSpan.FromDays(7), upcoming[i] - upcoming[i - 1]);
        }
    }

    [Fact]
    public void Weekly_schedule_with_several_days_only_occurs_on_those_days()
    {
        var entry = Entry("Weekly", ["Monday", "Wednesday"], DateTime.Today.AddDays(-30));

        for (var i = 0; i < 14; i++)
        {
            var date = DateTime.Today.AddDays(i);
            var expected = date.DayOfWeek is DayOfWeek.Monday or DayOfWeek.Wednesday;
            Assert.Equal(expected, entry.OccursOn(date));
        }
    }

    [Fact]
    public void Daily_schedule_occurs_every_day_from_the_start_date()
    {
        var entry = Entry("Daily", [], DateTime.Today);

        Assert.All(Enumerable.Range(0, 14), i => Assert.True(entry.OccursOn(DateTime.Today.AddDays(i))));
        Assert.False(entry.OccursOn(DateTime.Today.AddDays(-1)));
    }
}
