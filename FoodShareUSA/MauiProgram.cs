using CommunityToolkit.Maui;
using FoodShareUSA.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace FoodShareUSA
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();
            builder.Configuration.AddJsonFile("appsettings.json", optional: true, reloadOnChange: false);
            SupabaseImages.Configure(builder.Configuration);

            builder
                .UseMauiApp<App>()
                .UseMauiCommunityToolkit()
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                    fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
                });

            builder.Services.AddHttpClient<IRestaurantService, HttpRestaurantService>((serviceProvider, client) =>
            {
                client.BaseAddress = GetApiBaseAddress(serviceProvider.GetRequiredService<IConfiguration>());
            }).AddHttpMessageHandler<AuthTokenHandler>();

            builder.Services.AddHttpClient<IOrderWorkflowClient, HttpOrderWorkflowClient>((serviceProvider, client) =>
            {
                client.BaseAddress = GetApiBaseAddress(serviceProvider.GetRequiredService<IConfiguration>());
            }).AddHttpMessageHandler<AuthTokenHandler>();

            builder.Services.AddHttpClient<IPickupScheduleApi, HttpPickupScheduleApi>((serviceProvider, client) =>
            {
                client.BaseAddress = GetApiBaseAddress(serviceProvider.GetRequiredService<IConfiguration>());
            }).AddHttpMessageHandler<AuthTokenHandler>();

            builder.Services.AddHttpClient<IGleanerQueueService, HttpGleanerQueueService>((serviceProvider, client) =>
            {
                client.BaseAddress = GetApiBaseAddress(serviceProvider.GetRequiredService<IConfiguration>());
            }).AddHttpMessageHandler<AuthTokenHandler>();

            builder.Services.AddSingleton<ICartService, CartService>();
            builder.Services.AddSingleton<IDeviceLocationService, DeviceLocationService>();
            builder.Services.AddSingleton<ITokenStore, SecureTokenStore>();
            builder.Services.AddTransient<AuthTokenHandler>();

            builder.Services.AddHttpClient<IAuthClientService, HttpAuthClientService>((serviceProvider, client) =>
            {
                client.BaseAddress = GetApiBaseAddress(serviceProvider.GetRequiredService<IConfiguration>());
            });

            builder.Services.AddHttpClient<IOrderService, HttpOrderService>((serviceProvider, client) =>
            {
                client.BaseAddress = GetApiBaseAddress(serviceProvider.GetRequiredService<IConfiguration>());
            }).AddHttpMessageHandler<AuthTokenHandler>();

#if DEBUG
    		builder.Logging.AddDebug();
#endif

            return builder.Build();
        }

        private static Uri GetApiBaseAddress(IConfiguration configuration)
        {
#if DEBUG
            var baseUrl = configuration["ApiSettings:BaseUrl"];
            if (string.IsNullOrWhiteSpace(baseUrl))
            {
                baseUrl = OperatingSystem.IsAndroid()
                    ? "http://10.0.2.2:62378/"
                    : "http://localhost:62378/";
            }
#else
            var baseUrl = configuration["ApiSettings:BaseUrl"];
            if (string.IsNullOrWhiteSpace(baseUrl))
            {
                throw new InvalidOperationException("Set ApiSettings:BaseUrl to the deployed HTTPS API URL before building a Release app.");
            }
#endif

            if (!Uri.TryCreate(baseUrl, UriKind.Absolute, out var uri))
            {
                throw new InvalidOperationException("ApiSettings:BaseUrl must be an absolute URI.");
            }
#if !DEBUG
            if (!string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("ApiSettings:BaseUrl must use HTTPS in Release.");
            }
#endif

            return uri.AbsoluteUri.EndsWith("/", StringComparison.Ordinal)
                ? uri
                : new Uri(uri.AbsoluteUri + "/", UriKind.Absolute);
        }
    }
}
