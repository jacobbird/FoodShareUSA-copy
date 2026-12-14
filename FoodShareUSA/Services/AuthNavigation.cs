using FoodShareUSA.Models;

namespace FoodShareUSA.Services;

public static class AuthNavigation
{
    public static async Task NavigateAfterSignInAsync(AuthResponseDto auth)
    {
        (Shell.Current as AppShell)?.ApplyRoles(auth.Roles);
        var destination = auth.Roles.Contains("Driver", StringComparer.OrdinalIgnoreCase)
            && !auth.Roles.Contains("Restaurant", StringComparer.OrdinalIgnoreCase)
                ? "//GleanerRequests"
                : auth.Roles.Contains("Restaurant", StringComparer.OrdinalIgnoreCase)
                    ? "//RestaurantList"
                    : "//Home";
        await Shell.Current.GoToAsync(destination);
    }
}
