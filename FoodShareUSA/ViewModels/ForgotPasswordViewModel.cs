using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using FoodShareUSA.Services;

namespace FoodShareUSA.ViewModels;

public sealed class ForgotPasswordViewModel : INotifyPropertyChanged
{
    private readonly IAuthClientService authService;
    private string email = string.Empty;
    private string code = string.Empty;
    private string newPassword = string.Empty;
    private string confirmPassword = string.Empty;
    private string? message;
    private bool isError;
    private bool isBusy;

    public ForgotPasswordViewModel(IAuthClientService authService)
    {
        this.authService = authService;
        RequestCodeCommand = new Command(async () => await RequestCodeAsync(), () => !IsBusy);
        ResetPasswordCommand = new Command(async () => await ResetPasswordAsync(), () => !IsBusy);
        BackToLoginCommand = new Command(async () => await Shell.Current.GoToAsync(".."));
    }

    public string Email
    {
        get => email;
        set => SetProperty(ref email, value);
    }

    public string Code
    {
        get => code;
        set => SetProperty(ref code, value);
    }

    public string NewPassword
    {
        get => newPassword;
        set => SetProperty(ref newPassword, value);
    }

    public string ConfirmPassword
    {
        get => confirmPassword;
        set => SetProperty(ref confirmPassword, value);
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
                ((Command)RequestCodeCommand).ChangeCanExecute();
                ((Command)ResetPasswordCommand).ChangeCanExecute();
            }
        }
    }

    public ICommand RequestCodeCommand { get; }

    public ICommand ResetPasswordCommand { get; }

    public ICommand BackToLoginCommand { get; }

    public event PropertyChangedEventHandler? PropertyChanged;

    private async Task RequestCodeAsync()
    {
        if (string.IsNullOrWhiteSpace(Email) || !Email.Contains('@'))
        {
            Show("Enter the email address for your account.", true);
            return;
        }

        IsBusy = true;
        try
        {
            var resetCode = await authService.RequestPasswordResetAsync(Email.Trim());
            if (string.IsNullOrWhiteSpace(resetCode))
            {
                Show("If that email is registered, a reset code has been created. Enter it below.", false);
                return;
            }

            // The server only returns the code directly in development, where no email is sent.
            Code = resetCode;
            Show("Reset code created and filled in below. Choose a new password.", false);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            Show("Could not reach the server. Check your connection and try again.", true);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task ResetPasswordAsync()
    {
        if (string.IsNullOrWhiteSpace(Email) || string.IsNullOrWhiteSpace(Code))
        {
            Show("Enter your email and the reset code.", true);
            return;
        }

        if (NewPassword != ConfirmPassword)
        {
            Show("The passwords do not match.", true);
            return;
        }

        var passwordError = ValidatePassword(NewPassword);
        if (passwordError is not null)
        {
            Show(passwordError, true);
            return;
        }

        IsBusy = true;
        try
        {
            await authService.ResetPasswordAsync(Email.Trim(), Code.Trim(), NewPassword);
            Show("Password reset. You can now log in with your new password.", false);
            await Task.Delay(1200);
            await Shell.Current.GoToAsync("..");
        }
        catch (InvalidOperationException ex)
        {
            Show(ex.Message, true);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            Show("Could not reach the server. Check your connection and try again.", true);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private static string? ValidatePassword(string password)
    {
        if (password.Length < 6
            || !password.Any(char.IsUpper)
            || !password.Any(char.IsLower)
            || !password.Any(char.IsDigit)
            || password.All(char.IsLetterOrDigit))
        {
            return "Password needs 6+ characters with an uppercase letter, a lowercase letter, a digit and a symbol.";
        }

        return null;
    }

    private void Show(string text, bool error)
    {
        IsError = error;
        Message = text;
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
