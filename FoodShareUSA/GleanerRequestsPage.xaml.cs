using FoodShareUSA.Services;
using FoodShareUSA.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace FoodShareUSA;

public partial class GleanerRequestsPage : ContentPage
{
    private readonly DriverDashboardViewModel viewModel;
    private bool isDriver = true;

    public GleanerRequestsPage()
    {
        InitializeComponent();
        var services = IPlatformApplication.Current?.Services
            ?? throw new InvalidOperationException("The MAUI service provider is unavailable.");

        viewModel = new DriverDashboardViewModel(
            services.GetRequiredService<IOrderWorkflowClient>(),
            services.GetRequiredService<IDeviceLocationService>());
        BindingContext = viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        var roles = (Shell.Current as AppShell)?.CurrentRoles;
        isDriver = roles is null || roles.Contains("Driver", StringComparer.OrdinalIgnoreCase);
        var isDonor = roles is not null && roles.Contains("Restaurant", StringComparer.OrdinalIgnoreCase);
        DriverSection.IsVisible = isDriver;
        WeeklyScheduleSection.IsVisible = isDriver || isDonor;
        WeeklyScheduleTitle.Text = isDonor && !isDriver ? "Your weekly schedule" : "Weekly schedule of donor pickups";
        if (isDriver || isDonor)
        {
            await ShowWeeklyScheduleAsync(isDriver);
        }

        if (isDriver)
        {
            await viewModel.StartAsync();
        }
    }

    // Gleaners see every donor's schedule; donors see their own and can delete them.
    private async Task ShowWeeklyScheduleAsync(bool allSchedules)
    {
        WeeklyScheduleList.Children.Clear();
        IReadOnlyList<Models.ScheduleEntryDto> schedules = [];
        try
        {
            var api = IPlatformApplication.Current!.Services.GetRequiredService<IPickupScheduleApi>();
            schedules = allSchedules ? await api.GetWeeklyAsync() : await api.GetMineAsync();
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            WeeklyScheduleList.Children.Add(new Label { Text = "Could not load the weekly schedule.", TextColor = Color.FromArgb("#B3261E") });
            return;
        }

        for (var offset = 0; offset < 7; offset++)
        {
            var date = DateTime.Today.AddDays(offset);
            var card = new VerticalStackLayout { Spacing = 4 };
            card.Children.Add(new Label
            {
                Text = offset == 0 ? $"{date.DayOfWeek} (today)" : date.DayOfWeek.ToString(),
                FontAttributes = FontAttributes.Bold
            });

            var entries = schedules.Where(entry => entry.OccursOn(date)).OrderBy(entry => entry.DeliveryTime).ToList();
            if (entries.Count == 0)
            {
                card.Children.Add(new Label { Text = "No pickups scheduled." });
            }

            foreach (var entry in entries)
            {
                card.Children.Add(new Label { Text = $"{entry.TimeText} - {entry.RestaurantName}, {entry.RestaurantAddress}" });
                if (!allSchedules)
                {
                    var delete = new Button { Text = "Delete schedule", BackgroundColor = Color.FromArgb("#B3261E") };
                    delete.Clicked += async (_, _) =>
                    {
                        try
                        {
                            await IPlatformApplication.Current!.Services.GetRequiredService<IPickupScheduleApi>().DeleteAsync(entry.Id);
                        }
                        catch (HttpRequestException)
                        {
                            await DisplayAlertAsync("Could not delete", "Try again.", "OK");
                        }

                        await ShowWeeklyScheduleAsync(allSchedules);
                    };
                    card.Children.Add(delete);
                }
            }

            WeeklyScheduleList.Children.Add(new Border
            {
                Padding = 12,
                StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 8 },
                BackgroundColor = Color.FromArgb("#F2FFFFFF"),
                Content = card
            });
        }
    }

    protected override void OnDisappearing()
    {
        if (isDriver)
        {
            viewModel.Stop();
        }
        base.OnDisappearing();
    }
}
