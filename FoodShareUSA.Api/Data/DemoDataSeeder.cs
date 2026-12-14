using FoodShareUSA.Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace FoodShareUSA.Api.Data;

public static class DemoDataSeeder
{
    public const string CustomerEmail = "customer.demo@foodshare.test";
    public const string RestaurantEmail = "restaurant.demo@foodshare.test";
    public const string DriverEmail = "driver.demo@foodshare.test";
    public const string Password = "Demo123!";

    private static readonly Guid MenuItemId = Guid.Parse("20000000-0000-0000-0000-000000000001");
    private static readonly Guid SeasonalFruitBoxItemId = Guid.Parse("20000000-0000-0000-0000-000000000002");
    private static readonly Guid VegetableSoupItemId = Guid.Parse("20000000-0000-0000-0000-000000000003");

    public static async Task SeedAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        var db = services.GetRequiredService<AppDbContext>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();

        foreach (var role in new[] { "User", "Restaurant", "Driver" })
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                var result = await roleManager.CreateAsync(new IdentityRole(role));
                if (!result.Succeeded) throw new InvalidOperationException(string.Join("; ", result.Errors.Select(error => error.Description)));
            }
        }

        var customer = await EnsureUserAsync(userManager, CustomerEmail, "Demo Customer", "User");
        var restaurantUser = await EnsureUserAsync(userManager, RestaurantEmail, "Community Kitchen", "Restaurant");
        var driver = await EnsureUserAsync(userManager, DriverEmail, "Demo Driver", "Driver");
        var secondDriver = await EnsureUserAsync(userManager, "driver2.demo@foodshare.test", "Demo Driver Two", "Driver");
        var restaurantId = Guid.Parse(restaurantUser.Id);

        var coOpId = Guid.Parse("10000000-0000-0000-0000-000000000002");
        var bakeryId = Guid.Parse("10000000-0000-0000-0000-000000000003");
        var restaurants = new[]
        {
            new RestaurantCatalog { Id = restaurantId, Name = "Community Kitchen", Description = "Fresh, nourishing meals made with local ingredients.", Address = "120 Market Street, Seattle, WA", Availability = "Open today, 10 AM–8 PM", Latitude = 47.6095, Longitude = -122.3371 },
            new RestaurantCatalog { Id = coOpId, Name = "Green Table Co-op", Description = "Seasonal plant-forward plates and produce boxes.", Address = "45 Pine Avenue, Seattle, WA", Availability = "Open today, 11 AM–7 PM", Latitude = 47.6132, Longitude = -122.3421 },
            new RestaurantCatalog { Id = bakeryId, Name = "Harbor Bakery", Description = "Bread, pastries, and neighborhood favorites.", Address = "8 Harbor Way, Seattle, WA", Availability = "Open today, 7 AM–4 PM", Latitude = 47.6038, Longitude = -122.3407 }
        };
        foreach (var restaurant in restaurants)
        {
            if (!await db.Restaurants.AnyAsync(item => item.Id == restaurant.Id, cancellationToken))
            {
                db.Restaurants.Add(restaurant);
            }
        }

        var discontinuedMenuItems = await db.MenuItems
            .Where(item => item.Id == MenuItemId || item.Id == VegetableSoupItemId || item.Id == SeasonalFruitBoxItemId)
            .ToListAsync(cancellationToken);
        db.MenuItems.RemoveRange(discontinuedMenuItems);

        var menuItems = new[]
        {
            new MenuCatalogItem { Id = Guid.Parse("20000000-0000-0000-0000-000000000008"), RestaurantId = restaurantId, Name = "Garden Salad", Description = "Crisp greens with seasonal vegetables and vinaigrette.", Price = 9m, Weight = 40m, Category = "Meat", IsAvailable = true },
            new MenuCatalogItem { Id = Guid.Parse("20000000-0000-0000-0000-000000000004"), RestaurantId = coOpId, Name = "Harvest Bowl", Description = "Brown rice, roasted vegetables, and herb dressing.", Price = 11m, Weight = 2m, Category = "Prepared/Deli", IsAvailable = true },
            new MenuCatalogItem { Id = Guid.Parse("20000000-0000-0000-0000-000000000005"), RestaurantId = coOpId, Name = "Market Produce Box", Description = "A weekly assortment from nearby farms.", Price = 18m, Weight = 8m, Category = "Produce", IsAvailable = true },
            new MenuCatalogItem { Id = Guid.Parse("20000000-0000-0000-0000-000000000009"), RestaurantId = coOpId, Name = "Lentil Stew", Description = "Slow-simmered lentils with tomatoes and herbs.", Price = 10.50m, Weight = 3m, Category = "Prepared/Deli", IsAvailable = true },
            new MenuCatalogItem { Id = Guid.Parse("20000000-0000-0000-0000-000000000006"), RestaurantId = bakeryId, Name = "Sourdough Loaf", Description = "Naturally leavened neighborhood sourdough.", Price = 7.50m, Weight = 2m, Category = "Bakery", IsAvailable = true },
            new MenuCatalogItem { Id = Guid.Parse("20000000-0000-0000-0000-000000000007"), RestaurantId = bakeryId, Name = "Pastry Assortment", Description = "Six assorted pastries baked this morning.", Price = 14m, Weight = 3m, Category = "Bakery", IsAvailable = true },
            new MenuCatalogItem { Id = Guid.Parse("20000000-0000-0000-0000-00000000000a"), RestaurantId = bakeryId, Name = "Seeded Bagel", Description = "Fresh baked bagel with toasted seeds.", Price = 3.50m, Weight = 1m, Category = "Bakery", IsAvailable = true }
        };
        foreach (var menuItem in menuItems)
        {
            var existing = await db.MenuItems.FindAsync([menuItem.Id], cancellationToken);
            if (existing is null)
            {
                db.MenuItems.Add(menuItem);
            }
            else
            {
                db.Entry(existing).CurrentValues.SetValues(menuItem);
            }
        }

        var customerId = Guid.Parse(customer.Id);
        var readyOrderId = Guid.Parse("30000000-0000-0000-0000-000000000001");
        if (!await db.Orders.AnyAsync(order => order.Id == readyOrderId, cancellationToken))
        {
            var readyItem = new OrderItem(Guid.Parse("40000000-0000-0000-0000-000000000001"), readyOrderId, restaurantId, MenuItemId, "Community Kitchen", "Family Meal Box", 12.50m, 2);
            var readyOrder = new Order(readyOrderId, Guid.Parse(customer.Id), [readyItem], OrderStatuses.ReadyForPickup, DateTimeOffset.UtcNow.AddMinutes(-20), 25m,
                new Address("120 Market Street", "Seattle", "WA", "98101", "US"), PaymentStatuses.Authorized, 47.6095, -122.3371);
            db.Orders.Add(readyOrder);
            db.OrderItems.Add(readyItem);
        }

        var acceptedOrderId = Guid.Parse("30000000-0000-0000-0000-000000000002");
        if (!await db.Orders.AnyAsync(order => order.Id == acceptedOrderId, cancellationToken))
        {
            var acceptedItem = new OrderItem(Guid.Parse("40000000-0000-0000-0000-000000000002"), acceptedOrderId, restaurantId, MenuItemId, "Community Kitchen", "Family Meal Box", 12.50m, 1);
            var acceptedOrder = new Order(acceptedOrderId, customerId, [acceptedItem], OrderStatuses.AcceptedByRestaurant, DateTimeOffset.UtcNow.AddMinutes(-5), 12.50m,
                new Address("120 Market Street", "Seattle", "WA", "98101", "US"), PaymentStatuses.Authorized, 47.6095, -122.3371);
            db.Orders.Add(acceptedOrder);
            db.OrderItems.Add(acceptedItem);
        }

        var driverAvailability = await db.DriverAvailability.FindAsync([Guid.Parse(driver.Id)], cancellationToken);
        var availability = new DriverAvailability
        {
            DriverId = Guid.Parse(driver.Id), Latitude = 47.6089, Longitude = -122.335, UpdatedAt = DateTimeOffset.UtcNow
        };
        if (driverAvailability is null)
        {
            db.DriverAvailability.Add(availability);
        }
        else
        {
            db.Entry(driverAvailability).CurrentValues.SetValues(availability);
        }

        var secondAvailability = await db.DriverAvailability.FindAsync([Guid.Parse(secondDriver.Id)], cancellationToken);
        var secondDriverAvailability = new DriverAvailability
        {
            DriverId = Guid.Parse(secondDriver.Id), Latitude = 47.615, Longitude = -122.341, UpdatedAt = DateTimeOffset.UtcNow
        };
        if (secondAvailability is null)
        {
            db.DriverAvailability.Add(secondDriverAvailability);
        }
        else
        {
            db.Entry(secondAvailability).CurrentValues.SetValues(secondDriverAvailability);
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    private static async Task<ApplicationUser> EnsureUserAsync(
        UserManager<ApplicationUser> userManager,
        string email,
        string displayName,
        string role)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user is null)
        {
            user = new ApplicationUser { UserName = email, Email = email, EmailConfirmed = true, DisplayName = displayName };
            var create = await userManager.CreateAsync(user, Password);
            if (!create.Succeeded) throw new InvalidOperationException(string.Join("; ", create.Errors.Select(error => error.Description)));
        }

        if (!await userManager.IsInRoleAsync(user, role))
        {
            var addRole = await userManager.AddToRoleAsync(user, role);
            if (!addRole.Succeeded) throw new InvalidOperationException(string.Join("; ", addRole.Errors.Select(error => error.Description)));
        }

        return user;
    }
}
