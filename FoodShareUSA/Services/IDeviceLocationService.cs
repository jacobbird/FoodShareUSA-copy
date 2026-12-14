namespace FoodShareUSA.Services;

public sealed record DriverCoordinates(double Latitude, double Longitude);

public interface IDeviceLocationService
{
    Task<DriverCoordinates?> GetCurrentLocationAsync(CancellationToken cancellationToken = default);
}
