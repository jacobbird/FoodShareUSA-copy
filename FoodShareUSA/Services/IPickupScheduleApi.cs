using FoodShareUSA.Models;

namespace FoodShareUSA.Services;

public interface IPickupScheduleApi
{
    Task<IReadOnlyList<ScheduleEntryDto>> GetMineAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ScheduleEntryDto>> GetWeeklyAsync(CancellationToken cancellationToken = default);

    Task<ScheduleEntryDto> CreateAsync(PickupSchedule schedule, IReadOnlyList<string> days, CancellationToken cancellationToken = default);

    Task DeleteAsync(Guid scheduleId, CancellationToken cancellationToken = default);
}