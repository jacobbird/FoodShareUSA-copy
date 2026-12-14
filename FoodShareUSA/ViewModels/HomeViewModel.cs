using System.ComponentModel;
using System.Net.Mail;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using Microsoft.Maui.ApplicationModel.Communication;

namespace FoodShareUSA.ViewModels;

public sealed class HomeViewModel : INotifyPropertyChanged
{
    private string title = "Welcome to FoodShareUSA";
    private string description = "Find and share food with your community.";
    private string contactEmail = string.Empty;
    private string contactMessage = string.Empty;
    private string emailStatusMessage = string.Empty;

    public HomeViewModel()
    {
        SchedulePickupCommand = new Command(async () => await Shell.Current.GoToAsync("//SchedulePickup"));
        SendEmailCommand = new Command(async () => await SendEmailAsync());
    }

    public string Title
    {
        get => title;
        set => SetProperty(ref title, value);
    }

    public string Description
    {
        get => description;
        set => SetProperty(ref description, value);
    }

    public string ContactEmail
    {
        get => contactEmail;
        set => SetProperty(ref contactEmail, value);
    }

    public string ContactMessage
    {
        get => contactMessage;
        set => SetProperty(ref contactMessage, value);
    }

    public string EmailStatusMessage
    {
        get => emailStatusMessage;
        private set => SetProperty(ref emailStatusMessage, value);
    }

    public bool HasEmailStatusMessage => !string.IsNullOrWhiteSpace(EmailStatusMessage);

    public ICommand SchedulePickupCommand { get; }
    public ICommand SendEmailCommand { get; }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void SetProperty(ref string field, string value, [CallerMemberName] string? propertyName = null)
    {
        if (field == value)
        {
            return;
        }

        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        if (propertyName == nameof(EmailStatusMessage))
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(HasEmailStatusMessage)));
        }
    }

    private async Task SendEmailAsync()
    {
        var address = ContactEmail.Trim();
        var message = ContactMessage.Trim();

        if (!MailAddress.TryCreate(address, out _))
        {
            EmailStatusMessage = "Enter a valid email address.";
            return;
        }

        if (string.IsNullOrWhiteSpace(message))
        {
            EmailStatusMessage = "Enter a message before continuing.";
            return;
        }

        if (!Email.Default.IsComposeSupported)
        {
            EmailStatusMessage = "Email is not available on this device.";
            return;
        }

        try
        {
            await Email.Default.ComposeAsync(new EmailMessage
            {
                Subject = "Message for FoodShareUSA",
                Body = $"From: {address}{Environment.NewLine}{Environment.NewLine}{message}"
            });
            EmailStatusMessage = "Your email draft is ready. Send it from your email app.";
        }
        catch (FeatureNotSupportedException)
        {
            EmailStatusMessage = "Email is not available on this device.";
        }
        catch (OperationCanceledException)
        {
            EmailStatusMessage = "Email draft creation was cancelled.";
        }
    }
}
