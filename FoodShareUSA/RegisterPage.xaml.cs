using FoodShareUSA.Services;
using FoodShareUSA.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace FoodShareUSA;

public partial class RegisterPage : ContentPage
{
    public RegisterPage()
    {
        InitializeComponent();
        var services = IPlatformApplication.Current?.Services
            ?? throw new InvalidOperationException("The MAUI service provider is unavailable.");

        BindingContext = new RegisterViewModel(services.GetRequiredService<IAuthClientService>());
    }
}
