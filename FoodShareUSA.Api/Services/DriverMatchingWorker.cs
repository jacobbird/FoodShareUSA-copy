namespace FoodShareUSA.Api.Services;

public sealed class DriverMatchingWorker(
    IServiceScopeFactory scopeFactory,
    ILogger<DriverMatchingWorker> logger) : BackgroundService
{
    private static readonly TimeSpan RetryInterval = TimeSpan.FromSeconds(15);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(RetryInterval);

        do
        {
            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                var matchingService = scope.ServiceProvider.GetRequiredService<IDriverMatchingService>();
                await matchingService.MatchReadyOrdersAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Driver matching attempt failed.");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}