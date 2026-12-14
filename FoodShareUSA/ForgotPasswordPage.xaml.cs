using FoodShareUSA.Services;
using FoodShareUSA.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace FoodShareUSA;

public partial class ForgotPasswordPage : ContentPage
{
    public ForgotPasswordPage()
    {
        InitializeComponent();
        var services = IPlatformApplication.Current?.Services
            ?? throw new InvalidOperationException("The MAUI service provider is unavailable.");

        BindingContext = new ForgotPasswordViewModel(services.GetRequiredService<IAuthClientService>());
    }
}
