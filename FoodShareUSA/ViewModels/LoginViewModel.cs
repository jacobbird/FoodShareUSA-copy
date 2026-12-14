using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using FoodShareUSA.Services;

namespace FoodShareUSA.ViewModels;

public sealed class LoginViewModel : INotifyPropertyChanged
{
    private readonly IAuthClientService authService;
    private string email = string.Empty;
    private string password = string.Empty;
    private string? message;
    private bool isError;
    private bool isBusy;

    public LoginViewModel(IAuthClientService authService)
    {
        this.authService = authService;
        LoginCommand = new Command(async () => await LoginAsync(), () => !IsBusy);
        GoogleSignInCommand = new Command(async () => await SignInWithProviderAsync("google"), () => !IsBusy);
        AppleSignInCommand = new Command(async () => await SignInWithProviderAsync("apple"), () => !IsBusy);
        NavigateToRegisterCommand = new Command(async () => await Shell.Current.GoToAsync("Register"));
        ForgotPasswordCommand = new Command(async () => await Shell.Current.GoToAsync("ForgotPassword"));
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
                ((Command)LoginCommand).ChangeCanExecute();
                ((Command)GoogleSignInCommand).ChangeCanExecute();
                ((Command)AppleSignInCommand).ChangeCanExecute();
            }
        }
    }

    public ICommand LoginCommand { get; }

    public ICommand GoogleSignInCommand { get; }

    public ICommand AppleSignInCommand { get; }

    public ICommand NavigateToRegisterCommand { get; }

    public ICommand ForgotPasswordCommand { get; }

    public event PropertyChangedEventHandler? PropertyChanged;

    private async Task LoginAsync()
    {
        if (IsBusy)
        {
            return;
        }

        IsBusy = true;
        Message = null;
        IsError = false;

        try
        {
            var auth = await authService.LoginAsync(Email.Trim(), Password);
            if (auth is null)
            {
                IsError = true;
                Message = "Login failed. Check your credentials.";
                return;
            }

            Message = "Login successful.";
            await AuthNavigation.NavigateAfterSignInAsync(auth);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            IsError = true;
            Message = "Could not reach the server. Check your connection and try again.";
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
            var auth = await authService.LoginWithProviderAsync(provider);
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
