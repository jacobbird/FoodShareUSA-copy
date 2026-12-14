using FoodShareUSA.Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace FoodShareUSA.Api.Data;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options)
    : IdentityDbContext<ApplicationUser, IdentityRole, string>(options)
{
    public DbSet<Order> Orders => Set<Order>();

    public DbSet<OrderItem> OrderItems => Set<OrderItem>();

    public DbSet<PaymentRecord> Payments => Set<PaymentRecord>();

    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    public DbSet<DriverLocation> DriverLocations => Set<DriverLocation>();

    public DbSet<DriverAvailability> DriverAvailability => Set<DriverAvailability>();

    public DbSet<DriverOffer> DriverOffers => Set<DriverOffer>();

    public DbSet<RestaurantCatalog> Restaurants => Set<RestaurantCatalog>();

    public DbSet<MenuCatalogItem> MenuItems => Set<MenuCatalogItem>();

    public DbSet<GleanerCrew> Crews => Set<GleanerCrew>();

    public DbSet<PickupScheduleRecord> PickupSchedules => Set<PickupScheduleRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        if (Database.IsNpgsql())
        {
            modelBuilder.HasDefaultSchema("foodshareusa");
        }

        var order = modelBuilder.Entity<Order>();
        order.HasKey(entity => entity.Id);
        order.Property(entity => entity.UserId).IsRequired();
        order.Property(entity => entity.CustomerId);
        order.Property(entity => entity.Status).IsRequired();
        order.Property(entity => entity.CreatedAt).IsRequired();
        order.Property(entity => entity.TotalPrice).HasPrecision(18, 2).IsRequired();
        order.Property(entity => entity.PaymentStatus).IsRequired();
        order.Property(entity => entity.PickupLatitude);
        order.Property(entity => entity.PickupLongitude);
        order.OwnsOne(entity => entity.DriverAssignment);
        order.OwnsOne(entity => entity.PickupAddress);
        order.Ignore(entity => entity.Items);

        var orderItem = modelBuilder.Entity<OrderItem>();
        orderItem.HasKey(entity => entity.Id);
        orderItem.Property(entity => entity.OrderId).IsRequired();
        orderItem.Property(entity => entity.RestaurantName).IsRequired();
        orderItem.Property(entity => entity.Name).IsRequired();
        orderItem.Property(entity => entity.UnitPrice).HasPrecision(18, 2).IsRequired();
        orderItem.Property(entity => entity.Quantity).IsRequired();
        orderItem.Ignore(entity => entity.TotalPrice);
        orderItem.HasIndex(entity => entity.OrderId);

        var driverLocation = modelBuilder.Entity<DriverLocation>();
        driverLocation.HasKey(entity => entity.Id);
        driverLocation.Property(entity => entity.DriverId).IsRequired();
        driverLocation.Property(entity => entity.OrderId).IsRequired();
        driverLocation.Property(entity => entity.Timestamp).IsRequired();
        driverLocation.HasIndex(entity => new { entity.DriverId, entity.Timestamp });
        driverLocation.HasIndex(entity => new { entity.OrderId, entity.Timestamp });

        var driverAvailability = modelBuilder.Entity<DriverAvailability>();
        driverAvailability.HasKey(entity => entity.DriverId);
        driverAvailability.Property(entity => entity.Latitude).IsRequired();
        driverAvailability.Property(entity => entity.Longitude).IsRequired();
        driverAvailability.Property(entity => entity.UpdatedAt).IsRequired();
        driverAvailability.HasIndex(entity => entity.UpdatedAt);

        var driverOffer = modelBuilder.Entity<DriverOffer>();
        driverOffer.HasKey(entity => entity.Id);
        driverOffer.Property(entity => entity.Status).IsRequired();
        driverOffer.Property(entity => entity.OfferedAt).IsRequired();
        driverOffer.HasIndex(entity => new { entity.OrderId, entity.DriverId }).IsUnique();
        driverOffer.HasIndex(entity => new { entity.DriverId, entity.Status, entity.OfferedAt });

        var restaurant = modelBuilder.Entity<RestaurantCatalog>();
        restaurant.HasKey(entity => entity.Id);
        restaurant.Property(entity => entity.Name).IsRequired();
        restaurant.Property(entity => entity.Description).IsRequired();
        restaurant.Property(entity => entity.Address).IsRequired();
        restaurant.Property(entity => entity.Availability).IsRequired();

        var schedule = modelBuilder.Entity<PickupScheduleRecord>();
        schedule.HasKey(entity => entity.Id);
        schedule.Property(entity => entity.RestaurantName).IsRequired().HasMaxLength(200);
        schedule.Property(entity => entity.RestaurantAddress).IsRequired().HasMaxLength(300);
        schedule.Property(entity => entity.Frequency).IsRequired().HasMaxLength(20);
        schedule.Property(entity => entity.Days).IsRequired();
        schedule.HasIndex(entity => entity.OwnerId);

        var crew = modelBuilder.Entity<GleanerCrew>();
        crew.HasKey(entity => entity.Id);
        crew.Property(entity => entity.Name).IsRequired().HasMaxLength(80);
        crew.Property(entity => entity.Members).IsRequired();

        var menuItem = modelBuilder.Entity<MenuCatalogItem>();
        menuItem.HasKey(entity => entity.Id);
        menuItem.Property(entity => entity.Name).IsRequired();
        menuItem.Property(entity => entity.Description).IsRequired();
        menuItem.Property(entity => entity.Price).HasPrecision(18, 2).IsRequired();
        menuItem.Property(entity => entity.Weight).HasPrecision(18, 2).IsRequired();
        menuItem.Property(entity => entity.Category).IsRequired();
        menuItem.HasIndex(entity => entity.RestaurantId);

        var payment = modelBuilder.Entity<PaymentRecord>();
        payment.HasKey(entity => entity.IdempotencyKey);
        payment.Property(entity => entity.IdempotencyKey).HasMaxLength(200).IsRequired();
        payment.Property(entity => entity.Status).IsRequired();
        payment.Property(entity => entity.PaymentMethod).IsRequired();
        payment.Property(entity => entity.ProcessedAt).IsRequired();
        payment.HasIndex(entity => entity.OrderId);

        var refreshToken = modelBuilder.Entity<RefreshToken>();
        refreshToken.HasKey(entity => entity.Id);
        refreshToken.Property(entity => entity.UserId).IsRequired();
        refreshToken.Property(entity => entity.Token).HasMaxLength(200).IsRequired();
        refreshToken.Property(entity => entity.CreatedAt).IsRequired();
        refreshToken.Property(entity => entity.ExpiresAt).IsRequired();
        refreshToken.HasIndex(entity => entity.Token).IsUnique();
        refreshToken.HasIndex(entity => entity.UserId);

        var appUser = modelBuilder.Entity<ApplicationUser>();
        appUser.Property(entity => entity.DisplayName).HasMaxLength(200);
        appUser.Property(entity => entity.Address).HasMaxLength(400);
        appUser.Property(entity => entity.Vehicle).HasMaxLength(200);
        appUser.Property(entity => entity.AvatarContentType).HasMaxLength(100);
    }
}