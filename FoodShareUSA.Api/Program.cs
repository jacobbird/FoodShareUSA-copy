using FoodShareUSA.Api.Models;
using FoodShareUSA.Api.Data;
using FoodShareUSA.Api.Repositories;
using FoodShareUSA.Api.Services;
using FoodShareUSA.Api.Hubs;
using System.Text;
using Azure.Identity;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.IdentityModel.Tokens;
using Npgsql;

var builder = WebApplication.CreateBuilder(args);
var keyVaultName = builder.Configuration["KeyVaultName"];
if (!string.IsNullOrWhiteSpace(keyVaultName))
{
    builder.Configuration.AddAzureKeyVault(
        new Uri($"https://{keyVaultName}.vault.azure.net/"),
        new DefaultAzureCredential());
}

var signingKey = builder.Configuration["Auth:SigningKey"];
if (string.IsNullOrWhiteSpace(signingKey) || Encoding.UTF8.GetByteCount(signingKey) < 32)
{
    throw new InvalidOperationException("Auth:SigningKey must be configured with at least 32 bytes before the API can start.");
}

var issuer = builder.Configuration["Auth:Issuer"] ?? "FoodShareUSA.Api";
var audience = builder.Configuration["Auth:Audience"] ?? "FoodShareUSA.Client";
var databaseProvider = builder.Configuration["Database:Provider"]
    ?? (builder.Environment.IsDevelopment() ? "Sqlite" : "PostgreSql");
var connectionString = builder.Configuration.GetConnectionString("Orders");

builder.Services.AddDbContext<AppDbContext>(options =>
{
    if (string.Equals(databaseProvider, "Sqlite", StringComparison.OrdinalIgnoreCase))
    {
        if (!builder.Environment.IsDevelopment() && string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException("ConnectionStrings:Orders is required when SQLite is selected outside Development.");
        }

        options.UseSqlite(connectionString ?? "Data Source=foodshareusa.db");
    }
    else if (string.Equals(databaseProvider, "PostgreSql", StringComparison.OrdinalIgnoreCase)
        || string.Equals(databaseProvider, "Supabase", StringComparison.OrdinalIgnoreCase))
    {
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException("ConnectionStrings:Orders must contain the Supabase PostgreSQL connection string.");
        }

        options.UseNpgsql(connectionString);
    }
    else
    {
        throw new InvalidOperationException("Database:Provider must be either Sqlite or PostgreSql.");
    }
});

builder.Services
    .AddIdentityCore<ApplicationUser>(options =>
    {
        options.User.RequireUniqueEmail = true;
        options.SignIn.RequireConfirmedEmail = false;
    })
    .AddRoles<IdentityRole>()
    .AddSignInManager()
    .AddEntityFrameworkStores<AppDbContext>()
    .AddDefaultTokenProviders();

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = issuer,
            ValidAudience = audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey))
        };
    });
builder.Services.AddSignalR();

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("CustomerPolicy", policy =>
        policy.RequireAuthenticatedUser().RequireRole("User", "Restaurant", "Admin"));

    options.AddPolicy("RestaurantPolicy", policy =>
        policy.RequireAuthenticatedUser().RequireRole("Restaurant", "Admin"));

    options.AddPolicy("DriverPolicy", policy =>
        policy.RequireAuthenticatedUser().RequireRole("Driver", "Admin"));

    options.AddPolicy("StaffPolicy", policy =>
        policy.RequireAuthenticatedUser().RequireRole("Restaurant", "Driver", "Admin"));
});

builder.Services.AddScoped<IOrderRepository, OrderRepository>();
builder.Services.AddScoped<IDriverLocationRepository, DriverLocationRepository>();
builder.Services.AddScoped<IDriverAvailabilityRepository, DriverAvailabilityRepository>();
builder.Services.AddScoped<IDriverOfferRepository, DriverOfferRepository>();
builder.Services.AddScoped<IOrderService, OrderService>();
builder.Services.AddScoped<IDriverMatchingService, DriverMatchingService>();
builder.Services.AddScoped<IOrderEventsService, OrderEventsService>();
builder.Services.AddScoped<IPaymentService, PaymentService>();
builder.Services.AddHttpClient<ISupabaseAuthClient, SupabaseAuthClient>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IEmailSender, SmtpEmailSender>();
builder.Services.AddScoped<IProfileService, ProfileService>();
builder.Services.AddScoped<RestaurantCatalogService>();
builder.Services.AddHostedService<DriverMatchingWorker>();
var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    if (string.Equals(databaseProvider, "Sqlite", StringComparison.OrdinalIgnoreCase))
    {
        await dbContext.Database.MigrateAsync();
    }
    else
    {
        // EnsureCreated skips table creation when the database already has tables (Supabase ships its own).
        var databaseCreator = dbContext.GetService<IRelationalDatabaseCreator>();
        if (!await databaseCreator.ExistsAsync())
        {
            await databaseCreator.CreateAsync();
        }

        try
        {
            await databaseCreator.CreateTablesAsync();
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.DuplicateTable)
        {
        }
    }

    if (app.Environment.IsDevelopment() && builder.Configuration.GetValue("DemoData:Enabled", true))
    {
        await DemoDataSeeder.SeedAsync(scope.ServiceProvider);
    }
}

app.MapGet("/", () => Results.Ok(new { service = "FoodShareUSA API" }));
app.MapGet("/health/ready", async (AppDbContext dbContext, CancellationToken cancellationToken) =>
    await dbContext.Database.CanConnectAsync(cancellationToken)
        ? Results.Ok(new { status = "ready" })
        : Results.StatusCode(StatusCodes.Status503ServiceUnavailable));

app.MapGet("/restaurants", async (RestaurantCatalogService catalog, CancellationToken cancellationToken) =>
    Results.Ok(await catalog.GetRestaurantsAsync(cancellationToken)));

app.MapGet("/restaurants/{id:guid}", async (Guid id, RestaurantCatalogService catalog, CancellationToken cancellationToken) =>
{
    var restaurant = await catalog.GetRestaurantAsync(id, cancellationToken);
    return restaurant is null ? Results.NotFound() : Results.Ok(restaurant);
});

app.MapGet("/restaurants/{id:guid}/menu", async (Guid id, RestaurantCatalogService catalog, CancellationToken cancellationToken) =>
    Results.Ok(await catalog.GetMenuAsync(id, cancellationToken)));

app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/api/restaurants/me", async (
    HttpContext httpContext,
    RestaurantCatalogService catalog,
    CancellationToken cancellationToken) =>
{
    if (!Guid.TryParse(httpContext.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value, out var ownerId))
    {
        return Results.Unauthorized();
    }

    var restaurant = await catalog.GetMyRestaurantAsync(ownerId, cancellationToken);
    return restaurant is null ? Results.NotFound() : Results.Ok(restaurant);
}).RequireAuthorization("RestaurantPolicy");

app.MapPut("/api/restaurants/me", async (
    RestaurantCatalogUpdate update,
    HttpContext httpContext,
    RestaurantCatalogService catalog,
    CancellationToken cancellationToken) =>
{
    if (!Guid.TryParse(httpContext.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value, out var ownerId))
    {
        return Results.Unauthorized();
    }

    if (string.IsNullOrWhiteSpace(update.Name)
        || string.IsNullOrWhiteSpace(update.Description)
        || string.IsNullOrWhiteSpace(update.Address)
        || string.IsNullOrWhiteSpace(update.Availability))
    {
        return Results.BadRequest(new { error = "Name, description, address, and availability are required." });
    }

    return Results.Ok(await catalog.UpsertMyRestaurantAsync(ownerId, update, cancellationToken));
}).RequireAuthorization("RestaurantPolicy");

app.MapDelete("/api/restaurants/me", async (
    HttpContext httpContext,
    RestaurantCatalogService catalog,
    CancellationToken cancellationToken) =>
{
    if (!Guid.TryParse(httpContext.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value, out var ownerId))
    {
        return Results.Unauthorized();
    }

    return await catalog.DeleteMyRestaurantAsync(ownerId, cancellationToken)
        ? Results.NoContent()
        : Results.NotFound();
}).RequireAuthorization("RestaurantPolicy");

app.MapHub<OrderHub>("/hubs/orders").RequireAuthorization();

app.MapPost("/api/auth/register", async (RegisterRequest request, IAuthService authService, CancellationToken cancellationToken) =>
{
    var result = await authService.RegisterAsync(request, cancellationToken);
    if (!result.Succeeded)
    {
        return Results.BadRequest(new { errors = result.Errors });
    }

    return Results.Ok(new RegisterResponse(result.UserId, result.Email, result.ConfirmationToken));
});

app.MapPost("/api/auth/login", async (LoginRequest request, IAuthService authService, CancellationToken cancellationToken) =>
{
    var auth = await authService.LoginAsync(request, cancellationToken);
    return auth is null ? Results.Unauthorized() : Results.Ok(auth);
});

app.MapPost("/api/auth/supabase", async (
    SupabaseAuthExchangeRequest request,
    IAuthService authService,
    CancellationToken cancellationToken) =>
{
    try
    {
        var auth = await authService.LoginWithSupabaseAsync(request, cancellationToken);
        return auth is null ? Results.Unauthorized() : Results.Ok(auth);
    }
    catch (InvalidOperationException ex)
    {
        return Results.Problem(ex.Message, statusCode: StatusCodes.Status503ServiceUnavailable);
    }
});

app.MapPost("/api/auth/refresh", async (RefreshRequest request, IAuthService authService, CancellationToken cancellationToken) =>
{
    var auth = await authService.RefreshAsync(request.RefreshToken, cancellationToken);
    return auth is null ? Results.Unauthorized() : Results.Ok(auth);
});

app.MapPost("/api/auth/logout", async (LogoutRequest request, IAuthService authService, CancellationToken cancellationToken) =>
{
    var revoked = await authService.LogoutAsync(request.RefreshToken, cancellationToken);
    return revoked ? Results.Ok(new { message = "Logged out." }) : Results.NotFound(new { error = "Refresh token not found or already revoked." });
});

app.MapPost("/api/auth/confirm-email", async (ConfirmEmailRequest request, IAuthService authService) =>
{
    var confirmed = await authService.ConfirmEmailAsync(request.UserId, request.Token);
    return confirmed ? Results.Ok(new { message = "Email confirmed." }) : Results.BadRequest(new { error = "Email confirmation failed." });
});

app.MapPost("/api/auth/roles", async (AddRoleRequest request, HttpContext httpContext, IAuthService authService, CancellationToken cancellationToken) =>
{
    var userId = httpContext.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
    if (string.IsNullOrWhiteSpace(userId))
    {
        return Results.Unauthorized();
    }

    var result = await authService.AddRoleAsync(userId, request.Role, cancellationToken);
    return result.Succeeded ? Results.Ok(new { message = "Role added." }) : Results.BadRequest(new { errors = new[] { result.Error } });
}).RequireAuthorization();

app.MapPost("/api/auth/forgot-password", async (
    ForgotPasswordRequest request,
    IAuthService authService,
    IEmailSender emailSender,
    IWebHostEnvironment environment,
    CancellationToken cancellationToken) =>
{
    if (string.IsNullOrWhiteSpace(request.Email))
    {
        return Results.BadRequest(new { error = "Email is required." });
    }

    if (!environment.IsDevelopment() && !emailSender.IsConfigured)
    {
        return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
    }

    var code = await authService.CreatePasswordResetCodeAsync(request.Email.Trim());
    if (environment.IsDevelopment())
    {
        return Results.Ok(new
        {
            message = "If that email is registered, a reset code has been created.",
            resetCode = code
        });
    }

    if (code is not null)
    {
        await emailSender.SendPasswordResetCodeAsync(request.Email.Trim(), code, cancellationToken);
    }

    return Results.Ok(new { message = "If that email is registered, a reset code has been sent." });
});

app.MapPost("/api/auth/reset-password", async (ResetPasswordRequest request, IAuthService authService) =>
{
    var result = await authService.ResetPasswordAsync(request);
    return result.Succeeded ? Results.Ok(new { message = "Password has been reset." }) : Results.BadRequest(new { errors = result.Errors });
});

app.MapGet("/api/profile", async (HttpContext httpContext, IProfileService profileService) =>
{
    var userId = httpContext.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
    if (string.IsNullOrWhiteSpace(userId))
    {
        return Results.Unauthorized();
    }

    var profile = await profileService.GetAsync(userId);
    return profile is null ? Results.NotFound() : Results.Ok(profile);
}).RequireAuthorization();

app.MapPut("/api/profile", async (HttpContext httpContext, UpdateProfileRequest request, IProfileService profileService) =>
{
    var userId = httpContext.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
    if (string.IsNullOrWhiteSpace(userId))
    {
        return Results.Unauthorized();
    }

    var profile = await profileService.UpdateAsync(userId, request);
    return profile is null ? Results.NotFound() : Results.Ok(profile);
}).RequireAuthorization();

app.MapPost("/api/profile/avatar", async (HttpContext httpContext, IProfileService profileService) =>
{
    var userId = httpContext.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
    if (string.IsNullOrWhiteSpace(userId))
    {
        return Results.Unauthorized();
    }

    if (!httpContext.Request.HasFormContentType)
    {
        return Results.BadRequest(new { error = "Form data is required." });
    }

    var form = await httpContext.Request.ReadFormAsync();
    var file = form.Files["avatar"];
    if (file is null || file.Length == 0)
    {
        return Results.BadRequest(new { error = "Avatar file is required." });
    }

    await using var stream = file.OpenReadStream();
    using var memory = new MemoryStream();
    await stream.CopyToAsync(memory);

    var updated = await profileService.UploadAvatarAsync(userId, memory.ToArray(), file.ContentType);
    return updated ? Results.Ok(new { message = "Avatar updated." }) : Results.NotFound();
}).RequireAuthorization();

app.MapGet("/api/profile/avatar", async (HttpContext httpContext, IProfileService profileService) =>
{
    var userId = httpContext.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
    if (string.IsNullOrWhiteSpace(userId))
    {
        return Results.Unauthorized();
    }

    var avatar = await profileService.GetAvatarAsync(userId);
    if (avatar is null)
    {
        return Results.NotFound();
    }

    return Results.File(avatar.Value.Bytes, avatar.Value.ContentType);
}).RequireAuthorization();

app.MapGet("/api/orders/{id:guid}", async (Guid id, IOrderService orderService, CancellationToken cancellationToken) =>
{
    var order = await orderService.GetByIdAsync(id, cancellationToken);
    return order is null ? Results.NotFound() : Results.Ok(order);
}).RequireAuthorization();

app.MapGet("/api/orders/{id:guid}/gleaner-queue", async (Guid id, IOrderService orderService, AppDbContext dbContext, CancellationToken cancellationToken) =>
{
    var order = await orderService.GetByIdAsync(id, cancellationToken);
    if (order is null)
    {
        return Results.NotFound();
    }

    var waiting = await orderService.GetWaitingOrdersAsync(cancellationToken);
    var crews = await dbContext.Crews.AsNoTracking().ToArrayAsync(cancellationToken);
    var crewNames = crews.OrderBy(crew => crew.CreatedAt).ThenBy(crew => crew.Id).Select(crew => crew.Name).ToArray();
    return Results.Ok(GleanerCrews.GetStatus(order, waiting, crewNames));
}).RequireAuthorization("CustomerPolicy");

app.MapGet("/api/crews", async (AppDbContext dbContext, CancellationToken cancellationToken) =>
{
    var crews = await dbContext.Crews.AsNoTracking().ToArrayAsync(cancellationToken);
    return Results.Ok(crews.OrderBy(crew => crew.CreatedAt).ThenBy(crew => crew.Id).Select(CrewDto.From));
}).RequireAuthorization();

app.MapPost("/api/crews", async (CrewRequest request, HttpContext httpContext, AppDbContext dbContext, CancellationToken cancellationToken) =>
{
    var name = request.Name?.Trim();
    if (string.IsNullOrWhiteSpace(name) || name.Length > 80)
    {
        return Results.BadRequest(new { error = "A crew name of up to 80 characters is required." });
    }

    var members = (request.Members ?? [])
        .Select(member => member?.Trim() ?? string.Empty)
        .Where(member => member.Length > 0)
        .ToArray();

    var existing = await dbContext.Crews.AsNoTracking().Select(crew => crew.Name).ToArrayAsync(cancellationToken);
    if (existing.Any(other => string.Equals(other, name, StringComparison.OrdinalIgnoreCase)))
    {
        return Results.Conflict(new { error = "A crew with that name already exists." });
    }

    Guid.TryParse(httpContext.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value, out var ownerId);
    var crew = new GleanerCrew
    {
        Id = Guid.NewGuid(),
        Name = name,
        Members = string.Join('\n', members),
        OwnerId = ownerId,
        CreatedAt = DateTimeOffset.UtcNow
    };
    dbContext.Crews.Add(crew);
    await dbContext.SaveChangesAsync(cancellationToken);
    return Results.Ok(CrewDto.From(crew));
}).RequireAuthorization("DriverPolicy");

app.MapPost("/api/schedules", async (ScheduleRequest request, HttpContext httpContext, AppDbContext dbContext, CancellationToken cancellationToken) =>
{
    var name = request.RestaurantName?.Trim();
    var address = request.RestaurantAddress?.Trim();
    if (string.IsNullOrWhiteSpace(name) || name.Length > 200 || string.IsNullOrWhiteSpace(address) || address.Length > 300)
    {
        return Results.BadRequest(new { error = "A donor name and address are required." });
    }

    var weekly = string.Equals(request.Frequency, "Weekly", StringComparison.OrdinalIgnoreCase);
    var days = weekly
        ? ScheduleDto.WeekDays.Where(day => (request.Days ?? []).Contains(day, StringComparer.OrdinalIgnoreCase)).ToArray()
        : ScheduleDto.WeekDays;
    if (days.Length == 0)
    {
        return Results.BadRequest(new { error = "Choose at least one day of the week." });
    }

    if (request.DeliveryTime < TimeSpan.Zero || request.DeliveryTime >= TimeSpan.FromDays(1))
    {
        return Results.BadRequest(new { error = "The delivery time must be within a single day." });
    }

    Guid.TryParse(httpContext.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value, out var ownerId);
    var record = new PickupScheduleRecord
    {
        Id = Guid.NewGuid(),
        OwnerId = ownerId,
        RestaurantId = request.RestaurantId,
        RestaurantName = name,
        RestaurantAddress = address,
        Frequency = weekly ? "Weekly" : "Daily",
        Days = string.Join(',', days),
        StartDate = request.StartDate.Date,
        DeliveryTime = request.DeliveryTime,
        CreatedAt = DateTimeOffset.UtcNow
    };
    dbContext.PickupSchedules.Add(record);
    await dbContext.SaveChangesAsync(cancellationToken);
    return Results.Ok(ScheduleDto.From(record));
}).RequireAuthorization();

app.MapGet("/api/schedules/mine", async (HttpContext httpContext, AppDbContext dbContext, CancellationToken cancellationToken) =>
{
    Guid.TryParse(httpContext.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value, out var ownerId);
    var records = await dbContext.PickupSchedules.AsNoTracking().Where(record => record.OwnerId == ownerId).ToArrayAsync(cancellationToken);
    return Results.Ok(records.OrderByDescending(record => record.CreatedAt).Select(ScheduleDto.From));
}).RequireAuthorization();

app.MapGet("/api/schedules/weekly", async (AppDbContext dbContext, CancellationToken cancellationToken) =>
{
    var records = await dbContext.PickupSchedules.AsNoTracking().ToArrayAsync(cancellationToken);
    return Results.Ok(records.OrderBy(record => record.DeliveryTime).ThenByDescending(record => record.CreatedAt).Select(ScheduleDto.From));
}).RequireAuthorization("DriverPolicy");

app.MapDelete("/api/schedules/{id:guid}", async (Guid id, HttpContext httpContext, AppDbContext dbContext, CancellationToken cancellationToken) =>
{
    var record = await dbContext.PickupSchedules.SingleOrDefaultAsync(candidate => candidate.Id == id, cancellationToken);
    if (record is null)
    {
        return Results.NotFound();
    }

    var userId = httpContext.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
    if (record.OwnerId.ToString() != userId && !httpContext.User.IsInRole("Admin"))
    {
        return Results.Forbid();
    }

    dbContext.PickupSchedules.Remove(record);
    await dbContext.SaveChangesAsync(cancellationToken);
    return Results.NoContent();
}).RequireAuthorization();

app.MapDelete("/api/crews/{id:guid}", async (Guid id, HttpContext httpContext, AppDbContext dbContext, CancellationToken cancellationToken) =>
{
    var crew = await dbContext.Crews.SingleOrDefaultAsync(candidate => candidate.Id == id, cancellationToken);
    if (crew is null)
    {
        return Results.NotFound();
    }

    var userId = httpContext.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
    if (crew.OwnerId.ToString() != userId && !httpContext.User.IsInRole("Admin"))
    {
        return Results.Forbid();
    }

    dbContext.Crews.Remove(crew);
    await dbContext.SaveChangesAsync(cancellationToken);
    return Results.NoContent();
}).RequireAuthorization("DriverPolicy");

app.MapPost("/api/orders", async (CreateOrderRequest request, HttpContext httpContext, IOrderService orderService, AppDbContext dbContext, CancellationToken cancellationToken) =>
{
    if (!Guid.TryParse(httpContext.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value, out var accountId))
    {
        return Results.Unauthorized();
    }

    request = request with { UserId = accountId };

    if ((!request.CustomerId.HasValue && request.UserId == Guid.Empty)
        || request.Items is null
        || request.Items.Count == 0)
    {
        return Results.BadRequest(new { error = "CustomerId or UserId and at least one order item are required." });
    }

    if (request.Items.Any(item => item.Quantity <= 0 || item.UnitPrice < 0))
    {
        return Results.BadRequest(new { error = "Order item quantity must be greater than zero and price cannot be negative." });
    }

    // Gleaners are matched by distance to the pickup point, so default it to the donor's location.
    var pickupLatitude = request.PickupLatitude;
    var pickupLongitude = request.PickupLongitude;
    if (pickupLatitude is null || pickupLongitude is null)
    {
        var donorId = request.Items[0].RestaurantId;
        var donor = await dbContext.Restaurants.AsNoTracking()
            .FirstOrDefaultAsync(candidate => candidate.Id == donorId, cancellationToken);
        if (donor is not null)
        {
            pickupLatitude = donor.Latitude;
            pickupLongitude = donor.Longitude;
        }
    }

    var orderId = Guid.NewGuid();
    var items = request.Items
        .Select(item => new OrderItem(
            Guid.NewGuid(),
            orderId,
            item.RestaurantId,
            item.MenuItemId,
            string.IsNullOrWhiteSpace(item.RestaurantName) ? "FoodShareUSA" : item.RestaurantName,
            item.Name,
            item.UnitPrice,
            item.Quantity))
        .ToArray();

    var order = new Order(
        orderId,
        request.UserId == Guid.Empty ? Guid.Empty : request.UserId,
        items,
        OrderStatuses.Created,
        DateTimeOffset.UtcNow,
        items.Sum(item => item.TotalPrice),
        request.PickupAddress,
        PaymentStatuses.Pending,
        pickupLatitude,
        pickupLongitude);

    order = order with { CustomerId = request.CustomerId };

    try
    {
        await orderService.CreateAsync(order, cancellationToken);
    }
    catch (OrderValidationException exception)
    {
        return Results.BadRequest(new { error = exception.Message });
    }
    var location = $"/api/orders/{order.Id}";
    return Results.Created(location, order);
}).RequireAuthorization("CustomerPolicy");

app.MapPut("/api/drivers/availability", async (
    DriverAvailabilityCheckInRequest request,
    HttpContext httpContext,
    IDriverAvailabilityRepository availabilityRepository,
    CancellationToken cancellationToken) =>
{
    var userId = httpContext.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
    if (!Guid.TryParse(userId, out var driverId))
    {
        return Results.Unauthorized();
    }

    if (request.Latitude is < -90 or > 90 || request.Longitude is < -180 or > 180)
    {
        return Results.BadRequest(new { error = "Latitude or longitude is out of range." });
    }

    await availabilityRepository.CheckInAsync(new DriverAvailability
    {
        DriverId = driverId,
        Latitude = request.Latitude,
        Longitude = request.Longitude,
        UpdatedAt = DateTimeOffset.UtcNow
    }, cancellationToken);

    return Results.Ok(new { updatedAt = DateTimeOffset.UtcNow });
}).RequireAuthorization("DriverPolicy");

app.MapPost("/api/orders/{id:guid}/payment", async (
    Guid id,
    ProcessPaymentRequest? request,
    HttpRequest httpRequest,
    IOrderService orderService,
    IPaymentService paymentService,
    CancellationToken cancellationToken) =>
{
    if (!httpRequest.Headers.TryGetValue("Idempotency-Key", out var keyValues)
        || string.IsNullOrWhiteSpace(keyValues.FirstOrDefault()))
    {
        return Results.BadRequest(new { error = "The Idempotency-Key header is required." });
    }

    var order = await orderService.GetByIdAsync(id, cancellationToken);
    if (order is null)
    {
        return Results.NotFound();
    }

    var idempotencyKey = keyValues.First()!;
    var existingPayment = await paymentService.GetByIdempotencyKeyAsync(idempotencyKey, cancellationToken);
    if (existingPayment is not null)
    {
        return Results.Ok(existingPayment);
    }

    if (!string.Equals(request?.PaymentMethod ?? "Stub", "Stub", StringComparison.OrdinalIgnoreCase))
    {
        return Results.BadRequest(new { error = "Only the Stub payment method is supported." });
    }

    var payment = await paymentService.ProcessStubAsync(order.Id, idempotencyKey, cancellationToken);
    return Results.Ok(payment);
}).RequireAuthorization("StaffPolicy");

app.MapGet("/api/users/{userId:guid}/orders", async (Guid userId, IOrderService orderService, CancellationToken cancellationToken) =>
    Results.Ok(await orderService.GetByUserIdAsync(userId, cancellationToken)))
    .RequireAuthorization("CustomerPolicy");

app.MapGet("/api/orders/driver/queue", async (
    HttpContext httpContext,
    IOrderService orderService,
    IDriverMatchingService matchingService,
    CancellationToken cancellationToken) =>
{
    if (!Guid.TryParse(httpContext.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value, out var driverId))
    {
        return Results.Unauthorized();
    }

    var offers = await matchingService.GetDriverOffersAsync(driverId, cancellationToken);
    var activeOrders = await orderService.GetByDriverIdAsync(driverId, cancellationToken);
    return Results.Ok(new { offers, activeOrders });
}).RequireAuthorization("DriverPolicy");

app.MapGet("/api/orders/driver/open", async (IOrderService orderService, CancellationToken cancellationToken) =>
    Results.Ok(await orderService.GetWaitingOrdersAsync(cancellationToken)))
    .RequireAuthorization("DriverPolicy");

app.MapPost("/api/orders/{id:guid}/gleaner-accept", async (
    Guid id,
    HttpContext httpContext,
    IOrderService orderService,
    IOrderEventsService eventsService,
    CancellationToken cancellationToken) =>
{
    if (!Guid.TryParse(httpContext.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value, out var driverId))
    {
        return Results.Unauthorized();
    }

    try
    {
        var order = await orderService.ClaimWaitingOrderAsync(id, driverId, cancellationToken);
        if (order is null)
        {
            return Results.NotFound();
        }

        await eventsService.BroadcastOrderStatusAsync(order, cancellationToken);
        return Results.Ok(order);
    }
    catch (OrderValidationException exception)
    {
        return Results.Conflict(new { error = exception.Message });
    }
}).RequireAuthorization("DriverPolicy");

app.MapGet("/api/orders/restaurant/queue", async (
    DateTimeOffset? from,
    DateTimeOffset? to,
    HttpContext httpContext,
    IOrderService orderService,
    CancellationToken cancellationToken) =>
{
    if (!Guid.TryParse(httpContext.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value, out var restaurantId))
    {
        return Results.Unauthorized();
    }

    return Results.Ok(await orderService.GetByRestaurantIdAsync(restaurantId, cancellationToken, from, to));
}).RequireAuthorization("RestaurantPolicy");

app.MapPost("/api/orders/{id:guid}/driver-response", async (
    Guid id,
    DriverOfferResponseRequest request,
    HttpContext httpContext,
    IDriverMatchingService matchingService,
    CancellationToken cancellationToken) =>
{
    if (!Guid.TryParse(httpContext.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value, out var driverId))
    {
        return Results.Unauthorized();
    }

    var responded = await matchingService.RespondToOfferAsync(id, driverId, request.Accept, cancellationToken);
    return responded ? Results.Ok() : Results.Conflict(new { error = "The offer is no longer available." });
}).RequireAuthorization("DriverPolicy");

app.MapPut("/api/orders/{id:guid}/status", async (Guid id, UpdateOrderStatusRequest request, HttpContext httpContext, IOrderService orderService, IOrderEventsService eventsService, CancellationToken cancellationToken) =>
{
    if (string.IsNullOrWhiteSpace(request.Status))
    {
        return Results.BadRequest(new { error = "Status is required." });
    }

    if (!Guid.TryParse(httpContext.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value, out var restaurantId))
    {
        return Results.Unauthorized();
    }

    var existingOrder = await orderService.GetByIdAsync(id, cancellationToken);
    if (existingOrder is null)
    {
        return Results.NotFound();
    }

    if (!existingOrder.Items.Any(item => item.RestaurantId == restaurantId)
        && !httpContext.User.IsInRole("Admin"))
    {
        return Results.Forbid();
    }

    try
    {
        var order = await orderService.UpdateStatusAsync(id, request.Status.Trim(), cancellationToken);
        if (order is null)
        {
            return Results.NotFound();
        }
        await eventsService.BroadcastOrderStatusAsync(order, cancellationToken);
        return Results.Ok(order);
    }
    catch (OrderValidationException exception)
    {
        return Results.BadRequest(new { error = exception.Message });
    }
}).RequireAuthorization("RestaurantPolicy");

app.MapPost("/api/orders/{id:guid}/accept", async (
    Guid id,
    HttpContext httpContext,
    IOrderService orderService,
    IOrderEventsService eventsService,
    CancellationToken cancellationToken) =>
{
    var userId = httpContext.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
    if (!Guid.TryParse(userId, out var driverId))
    {
        return Results.Unauthorized();
    }

    try
    {
        var order = await orderService.AssignDriverAsync(id, driverId, cancellationToken);
        if (order is null)
        {
            return Results.NotFound();
        }

        await eventsService.BroadcastOrderStatusAsync(order, cancellationToken);
        return Results.Ok(order);
    }
    catch (OrderValidationException exception)
    {
        return Results.BadRequest(new { error = exception.Message });
    }
}).RequireAuthorization("DriverPolicy");

app.MapPost("/api/orders/{id:guid}/complete", async (
    Guid id,
    HttpContext httpContext,
    IOrderService orderService,
    IOrderEventsService eventsService,
    CancellationToken cancellationToken) =>
{
    var userId = httpContext.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
    if (!Guid.TryParse(userId, out var driverId))
    {
        return Results.Unauthorized();
    }

    try
    {
        var order = await orderService.CompleteByDriverAsync(id, driverId, cancellationToken);
        if (order is null)
        {
            return Results.NotFound();
        }

        await eventsService.BroadcastOrderStatusAsync(order, cancellationToken);
        return Results.Ok(order);
    }
    catch (OrderValidationException exception)
    {
        return Results.BadRequest(new { error = exception.Message });
    }
}).RequireAuthorization("DriverPolicy");

app.Run();

public partial class Program;
