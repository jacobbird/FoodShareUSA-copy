using FoodShareUSA.Services;
namespace FoodShareUSA
{
    public partial class AppShell : Shell
    {
        public AppShell()
        {
            InitializeComponent();
            ApplyMenu(signedIn: false, hasDriver: false, hasDonor: false);
            Routing.RegisterRoute("RestaurantDetail", typeof(RestaurantDetailPage));
            Routing.RegisterRoute("Register", typeof(RegisterPage));
            Routing.RegisterRoute("ForgotPassword", typeof(ForgotPasswordPage));
            Routing.RegisterRoute("Checkout", typeof(CheckoutPage));
            Routing.RegisterRoute("DonorWaiting", typeof(DonorWaitingPage));
            Routing.RegisterRoute("GleanerCredentials", typeof(GleanerCredentialsPage));
            Routing.RegisterRoute("DonorCredentials", typeof(DonorCredentialsPage));
            Navigated += (_, _) => UpdateMenuHighlight();
            Loaded += async (_, _) => await RestoreSessionAsync();
            Loaded += (_, _) => UpdateMenuHighlight();
        }

        // Gleaners get their own request menu instead of the shopping tabs.
        // These buttons live in the flyout header/footer, so Shell does not highlight them itself.
        private void UpdateMenuHighlight()
        {
            var location = CurrentState?.Location?.ToString() ?? string.Empty;
            var selected = Color.FromRgba(128, 128, 128, 64);
            SupportersButton.BackgroundColor = location.Contains("Supporters") ? selected : Colors.Transparent;
            LoginButton.BackgroundColor = location.Contains("Login") ? selected : Colors.Transparent;
            GleanerRequestsButton.BackgroundColor = location.Contains("GleanerRequests") ? selected : Colors.Transparent;
            BecomeGleanerButton.BackgroundColor = location.Contains("Register") ? selected : Colors.Transparent;
        }

        private static readonly Color HoverColor = Color.FromRgba(128, 128, 128, 40);

        private void OnMenuPointerEntered(object? sender, PointerEventArgs e)
        {
            if (sender is Label label) label.BackgroundColor = HoverColor;
        }

        private void OnMenuPointerExited(object? sender, PointerEventArgs e)
        {
            if (sender is Label label) label.BackgroundColor = Colors.Transparent;
            UpdateMenuHighlight();
        }

        private async void OnLoginClicked(object? sender, EventArgs e)
        {
            FlyoutIsPresented = false;
            await GoToAsync("//Login");
        }

        private async Task RestoreSessionAsync()
        {
            var services = Handler?.MauiContext?.Services;
            if (services is null)
            {
                return;
            }

            try
            {
                var auth = await services.GetRequiredService<Services.IAuthClientService>().RefreshAsync();
                if (auth is null)
                {
                    return;
                }

                ApplyRoles(auth.Roles);
                await GoToAsync("//Home");
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or InvalidOperationException)
            {
                await DisplayAlertAsync("Connection unavailable", ex.Message, "OK");
            }
        }

        private async void OnSignOutClicked(object? sender, EventArgs e)
        {
            FlyoutIsPresented = false;
            try
            {
                var auth = Handler?.MauiContext?.Services.GetRequiredService<Services.IAuthClientService>()
                    ?? throw new InvalidOperationException("The auth service is unavailable.");
                await auth.LogoutAsync();
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                await DisplayAlertAsync("Signed out on this device", "The server could not revoke the session. Sign in again when your connection is restored.", "OK");
            }
            finally
            {
                currentRoles = null;
                ApplyMenu(signedIn: false, hasDriver: false, hasDonor: false);
                await GoToAsync("//Supporters");
            }
        }

        // Opens the device's own map app (or the browser on Windows) with a food bank search around the user.
        private async void OnFindFoodClicked(object? sender, EventArgs e)
        {
            FlyoutIsPresented = false;
            DriverCoordinates? location = null;
            try
            {
                var locationService = Handler?.MauiContext?.Services.GetRequiredService<IDeviceLocationService>();
                location = locationService is null ? null : await locationService.GetCurrentLocationAsync();
            }
            catch (Exception)
            {
            }

            var url = location is null
                ? "https://www.google.com/maps/search/food+banks+near+me"
                : FormattableString.Invariant($"https://www.google.com/maps/search/food+banks/@{location.Latitude:F5},{location.Longitude:F5},12z");
            await Launcher.Default.OpenAsync(new Uri(url));
        }

        private async void OnSupportersClicked(object? sender, EventArgs e)
        {
            FlyoutIsPresented = false;
            await GoToAsync("//Supporters");
        }

        private async void OnGleanerRequestsClicked(object? sender, EventArgs e)
        {
            FlyoutIsPresented = false;
            await GoToAsync("//GleanerRequests");
        }

        private async void OnShowDonorCredentialsClicked(object? sender, EventArgs e)
        {
            FlyoutIsPresented = false;
            await GoToAsync("DonorCredentials");
        }

        private async void OnShowGleanerCredentialsClicked(object? sender, EventArgs e)
        {
            FlyoutIsPresented = false;
            await GoToAsync("GleanerCredentials");
        }

        private async void OnBecomeGleanerClicked(object? sender, EventArgs e) => await BecomeAsync("Driver", "GleanerCredentials");

        private async void OnBecomeDonorClicked(object? sender, EventArgs e) => await BecomeAsync("Restaurant", "DonorCredentials");

        // Signed-in users add the role to their account; guests are sent to register instead.
        private async Task BecomeAsync(string role, string destination)
        {
            FlyoutIsPresented = false;
            if (currentRoles is null)
            {
                await GoToAsync("Register");
                return;
            }

            if (currentRoles.Contains(role, StringComparer.OrdinalIgnoreCase))
            {
                await DisplayAlertAsync("Already issued", "Credentials can only be issued once for this role.", "OK");
                return;
            }

            try
            {
                var auth = Handler?.MauiContext?.Services.GetRequiredService<Services.IAuthClientService>()
                    ?? throw new InvalidOperationException("The auth service is unavailable.");
                var updated = await auth.AddRoleAsync(role);
                if (updated is null)
                {
                    await DisplayAlertAsync("Sign in again", "Please log in again to finish adding this role.", "OK");
                    return;
                }

                ApplyRoles(updated.Roles);
                await GoToAsync(destination);
            }
            catch (Exception ex) when (ex is InvalidOperationException or HttpRequestException)
            {
                await DisplayAlertAsync("Could not add role", ex.Message, "OK");
            }
        }

        private IReadOnlyCollection<string>? currentRoles;

        public IReadOnlyCollection<string>? CurrentRoles => currentRoles;

        public void ApplyRoles(IEnumerable<string> roles)
        {
            currentRoles = roles.ToArray();
            ApplyMenu(signedIn: true,
                hasDriver: currentRoles.Contains("Driver", StringComparer.OrdinalIgnoreCase),
                hasDonor: currentRoles.Contains("Restaurant", StringComparer.OrdinalIgnoreCase));
        }

        // Until the user is properly signed in only Supporters, Login, Find Food and the two Become options are shown.
        private void ApplyMenu(bool signedIn, bool hasDriver, bool hasDonor)
        {
            var isGleaner = hasDriver && !hasDonor;
            DonorHeading.IsVisible = signedIn;
            DonorDivider.IsVisible = signedIn;
            GleanerHeading.IsVisible = signedIn;
            GleanerDivider.IsVisible = signedIn;
            HomeTab.FlyoutItemIsVisible = signedIn;
            GleanerRequestsButton.IsVisible = hasDriver || hasDonor;
            RequestsTab.FlyoutItemIsVisible = hasDonor;
            ShowDonorCredentialsButton.IsVisible = hasDonor;
            ShowGleanerCredentialsButton.IsVisible = hasDriver;
            SignOutButton.IsVisible = signedIn;
            SchedulePickupTab.FlyoutItemIsVisible = signedIn && !isGleaner;
            FoodDonorsTab.FlyoutItemIsVisible = signedIn && !isGleaner;
            CartTab.FlyoutItemIsVisible = signedIn && !isGleaner;
            BecomeGleanerButton.IsVisible = !hasDriver;
            SetFlyoutItemIsVisible(BecomeDonorItem, !hasDonor);
        }
    }
}
