using System.Net.Http.Json;
using FoodShareUSA.Models;

namespace FoodShareUSA.Services;

public sealed class HttpPickupScheduleApi(HttpClient httpClient) : IPickupScheduleApi
{
    public async Task<IReadOnlyList<ScheduleEntryDto>> GetMineAsync(CancellationToken cancellationToken = default) =>
        await httpClient.GetFromJsonAsync<ScheduleEntryDto[]>("api/schedules/mine", cancellationToken) ?? [];

    public async Task<IReadOnlyList<ScheduleEntryDto>> GetWeeklyAsync(CancellationToken cancellationToken = default) =>
        await httpClient.GetFromJsonAsync<ScheduleEntryDto[]>("api/schedules/weekly", cancellationToken) ?? [];

    public async Task<ScheduleEntryDto> CreateAsync(PickupSchedule schedule, IReadOnlyList<string> days, CancellationToken cancellationToken = default)
    {
        using var response = await httpClient.PostAsJsonAsync("api/schedules", new
        {
            RestaurantId = schedule.Restaurant.Id,
            RestaurantName = schedule.Restaurant.Name,
            RestaurantAddress = schedule.Restaurant.Address,
            schedule.Frequency,
            Days = days,
            schedule.StartDate,
            schedule.DeliveryTime
        }, cancellationToken);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<ScheduleEntryDto>(cancellationToken: cancellationToken))!;
    }

    public async Task DeleteAsync(Guid scheduleId, CancellationToken cancellationToken = default)
    {
        using var response = await httpClient.DeleteAsync($"api/schedules/{scheduleId:D}", cancellationToken);
        response.EnsureSuccessStatusCode();
    }
}