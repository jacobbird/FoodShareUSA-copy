using System.Text.Json;
using FoodShareUSA.Services;
using Microsoft.Extensions.DependencyInjection;

namespace FoodShareUSA;

public partial class DonorCredentialsPage : ContentPage
{
    public DonorCredentialsPage()
    {
        InitializeComponent();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        var tokenStore = IPlatformApplication.Current?.Services.GetRequiredService<ITokenStore>();
        var token = tokenStore is null ? null : await tokenStore.GetAccessTokenAsync();
        if (!TryReadClaims(token, out var claims))
        {
            EmailLabel.Text = "Not signed in";
            IdLabel.Text = "-";
            IssuedLabel.Text = "-";
            StatusLabel.Text = "Log in to view your credentials.";
            return;
        }

        var isDonor = claims.Roles.Contains("Restaurant", StringComparer.OrdinalIgnoreCase);
        EmailLabel.Text = claims.Email;
        IdLabel.Text = claims.Id;
        IssuedLabel.Text = claims.Issued.ToLocalTime().ToString("f");
        StatusLabel.Text = isDonor ? "Active" : "Not a food donor";
        WelcomeLabel.Text = isDonor ? "You are now a registered food donor." : "This account is not a food donor yet.";
    }

    private async void OnContinueClicked(object? sender, EventArgs e) =>
        await Shell.Current.GoToAsync("//DonorRequests");

    private static bool TryReadClaims(string? token, out (string Email, string Id, string[] Roles, DateTimeOffset Issued) claims)
    {
        claims = default;
        var parts = token?.Split('.');
        if (parts is not { Length: 3 })
        {
            return false;
        }

        try
        {
            var payload = parts[1].Replace('-', '+').Replace('_', '/');
            payload = payload.PadRight(payload.Length + (4 - payload.Length % 4) % 4, '=');
            using var doc = JsonDocument.Parse(Convert.FromBase64String(payload));
            var root = doc.RootElement;

            string Read(params string[] names)
            {
                foreach (var name in names)
                {
                    if (root.TryGetProperty(name, out var value))
                    {
                        return value.ToString();
                    }
                }

                return string.Empty;
            }

            var roles = new List<string>();
            foreach (var name in new[] { "role", "http://schemas.microsoft.com/ws/2008/06/identity/claims/role" })
            {
                if (!root.TryGetProperty(name, out var value))
                {
                    continue;
                }

                if (value.ValueKind == JsonValueKind.Array)
                {
                    roles.AddRange(value.EnumerateArray().Select(item => item.ToString()));
                }
                else
                {
                    roles.Add(value.ToString());
                }
            }

            claims = (
                Read("email", "http://schemas.xmlsoap.org/ws/2005/05/identity/claims/emailaddress", "unique_name"),
                Read("sub", "http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier"),
                roles.ToArray(),
                root.TryGetProperty("iat", out var iat) && iat.TryGetInt64(out var seconds)
                    ? DateTimeOffset.FromUnixTimeSeconds(seconds)
                    : DateTimeOffset.UtcNow);
            return true;
        }
        catch (Exception ex) when (ex is JsonException or FormatException)
        {
            return false;
        }
    }
}
