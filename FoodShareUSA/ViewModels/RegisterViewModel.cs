using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using FoodShareUSA.Services;

namespace FoodShareUSA.ViewModels;

public sealed class RegisterViewModel : INotifyPropertyChanged
{
    private readonly IAuthClientService authService;
    private string email = string.Empty;
    private string password = string.Empty;
    private string displayName = string.Empty;
    private string accountType = "Food Donor";
    private string? message;
    private bool isError;
    private bool isBusy;

    public RegisterViewModel(IAuthClientService authService)
    {
        this.authService = authService;
        RegisterCommand = new Command(async () => await RegisterAsync(), () => !IsBusy);
        GoogleSignInCommand = new Command(async () => await SignInWithProviderAsync("google"), () => !IsBusy);
        AppleSignInCommand = new Command(async () => await SignInWithProviderAsync("apple"), () => !IsBusy);
        BackToLoginCommand = new Command(async () => await Shell.Current.GoToAsync(".."));
    }

    public string Email
    {
        get => email;
        set => SetProperty(ref email, value);
    }

    public string Password
    {
        get => password;
        set => SetProperty(ref password, value);
    }

    public string DisplayName
    {
        get => displayName;
        set => SetProperty(ref displayName, value);
    }

    public string[] AccountTypes { get; } = ["Food Donor", "Gleaner", "Both"];

    public string AccountType
    {
        get => accountType;
        set => SetProperty(ref accountType, value);
    }

    public string? Message
    {
        get => message;
        private set => SetProperty(ref message, value);
    }

    public bool IsError
    {
        get => isError;
        private set => SetProperty(ref isError, value);
    }

    public bool IsBusy
    {
        get => isBusy;
        private set
        {
            if (SetProperty(ref isBusy, value))
            {
                ((Command)RegisterCommand).ChangeCanExecute();
                ((Command)GoogleSignInCommand).ChangeCanExecute();
                ((Command)AppleSignInCommand).ChangeCanExecute();
            }
        }
    }

    public ICommand RegisterCommand { get; }

    public ICommand GoogleSignInCommand { get; }

    public ICommand AppleSignInCommand { get; }

    public ICommand BackToLoginCommand { get; }

    public event PropertyChangedEventHandler? PropertyChanged;

    private async Task RegisterAsync()
    {
        if (IsBusy)
        {
            return;
        }

        var validationError = Validate();
        if (validationError is not null)
        {
            IsError = true;
            Message = validationError;
            return;
        }

        IsBusy = true;
        Message = null;

        try
        {
            var result = await authService.RegisterAsync(Email.Trim(), Password, DisplayName.Trim(), AccountType switch { "Gleaner" => "Driver", "Both" => "Restaurant,Driver", _ => "Restaurant" });
            if (result is null)
            {
                IsError = true;
                Message = "Registration failed.";
                return;
            }

            IsError = false;
            Message = "Registration successful. Redirecting to login...";
            await Task.Delay(750);
            await Shell.Current.GoToAsync("..");
        }
        catch (InvalidOperationException ex)
        {
            IsError = true;
            Message = ex.Message;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            IsError = true;
            Message = "Could not reach the server. Make sure the API is running and try again.";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task SignInWithProviderAsync(string provider)
    {
        if (IsBusy)
        {
            return;
        }

        IsBusy = true;
        IsError = false;
        Message = null;
        try
        {
            var role = AccountType switch
            {
                "Gleaner" => "Driver",
                "Both" => "Restaurant,Driver",
                _ => "Restaurant"
            };
            var auth = await authService.LoginWithProviderAsync(provider, role);
            if (auth is null)
            {
                throw new InvalidOperationException("Social sign-in did not return an application session.");
            }

            await AuthNavigation.NavigateAfterSignInAsync(auth);
        }
        catch (InvalidOperationException ex)
        {
            IsError = true;
            Message = ex.Message;
        }
        catch (NotSupportedException ex)
        {
            IsError = true;
            Message = ex.Message;
        }
        catch (TaskCanceledException)
        {
            IsError = true;
            Message = "Sign-in was cancelled or timed out.";
        }
        catch (HttpRequestException)
        {
            IsError = true;
            Message = "Could not reach the sign-in service. Check your connection and try again.";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private string? Validate()
    {
        if (string.IsNullOrWhiteSpace(DisplayName))
        {
            return "Enter your display name.";
        }

        var address = Email.Trim();
        if (address.Length == 0 || !address.Contains('@') || !address.Contains('.', StringComparison.Ordinal))
        {
            return "Enter a valid email address.";
        }

        if (Password.Length < 6
            || !Password.Any(char.IsDigit)
            || !Password.Any(char.IsLower)
            || !Password.Any(char.IsUpper)
            || Password.All(char.IsLetterOrDigit))
        {
            return "Password needs at least 6 characters with an uppercase letter, a lowercase letter, a number and a symbol.";
        }

        return null;
    }

    private bool SetProperty<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
        {
            return false;
        }

        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        return true;
    }
}
