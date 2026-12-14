using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FoodShareUSA.Api.Models;

namespace FoodShareUSA.Tests;

public sealed class GleanerQueueTests : IClassFixture<ApiWebApplicationFactory>
{
    private readonly HttpClient client;

    public GleanerQueueTests(ApiWebApplicationFactory factory)
    {
        client = factory.CreateClient();
    }

    [Fact]
    public void CrewFor_IsStableForTheSameOrder()
    {
        var orderId = Guid.NewGuid();

        Assert.Equal(GleanerCrews.CrewFor(orderId), GleanerCrews.CrewFor(orderId));
        Assert.Contains(GleanerCrews.CrewFor(orderId), GleanerCrews.Names);
    }

    [Fact]
    public void GetStatus_NumbersWaitingOrdersWithinTheirCrewOldestFirst()
    {
        var crewOrders = Enumerable.Range(0, 200)
            .Select(_ => NewOrder())
            .Where(order => GleanerCrews.CrewFor(order.Id) == GleanerCrews.Names[0])
            .Take(3)
            .ToArray();
        var otherCrewOrder = Enumerable.Range(0, 200)
            .Select(_ => NewOrder())
            .First(order => GleanerCrews.CrewFor(order.Id) != GleanerCrews.Names[0]);
        IReadOnlyList<Order> waiting = [crewOrders[0], otherCrewOrder, crewOrders[1], crewOrders[2]];

        var status = GleanerCrews.GetStatus(crewOrders[2], waiting);

        Assert.True(status.IsWaiting);
        Assert.Equal(GleanerCrews.Names[0], status.Crew);
        Assert.Equal(3, status.Position);
        Assert.Equal(3, status.CrewQueueLength);
    }

    [Fact]
    public void GetStatus_OrderNoLongerWaiting_HasNoPosition()
    {
        var status = GleanerCrews.GetStatus(NewOrder(), []);

        Assert.False(status.IsWaiting);
        Assert.Equal(0, status.Position);
    }

    [Fact]
    public async Task GetGleanerQueue_WithoutToken_ReturnsUnauthorized()
    {
        using var response = await client.GetAsync($"/api/orders/{Guid.NewGuid()}/gleaner-queue");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task NewOrder_JoinsGleanerQueueAtTheEndOfItsCrewLine()
    {
        await AuthenticateAsync("User");
        var first = await CreateOrderAsync();
        var second = await CreateOrderAsync();

        var firstStatus = await GetQueueStatusAsync(first.Id);
        var secondStatus = await GetQueueStatusAsync(second.Id);

        Assert.True(firstStatus.IsWaiting);
        Assert.True(secondStatus.IsWaiting);
        Assert.True(firstStatus.Position >= 1);
        Assert.True(secondStatus.Position >= 1);
        if (firstStatus.Crew == secondStatus.Crew)
        {
            Assert.True(firstStatus.Position < secondStatus.Position);
        }
    }

    [Fact]
    public async Task NewOrder_DefaultsPickupLocationToTheDonor()
    {
        await AuthenticateAsync("User");
        using var catalog = await client.GetAsync("/restaurants");
        var donors = await catalog.Content.ReadFromJsonAsync<List<System.Text.Json.JsonElement>>();
        var donor = donors![0];
        var donorId = donor.GetProperty("id").GetGuid();

        var request = new CreateOrderRequest(
            Guid.NewGuid(),
            [new CreateOrderItemRequest(donorId, Guid.NewGuid(), "Donor", "Dairy", 6m, 1)]);
        using var response = await client.PostAsJsonAsync("/api/orders", request);
        response.EnsureSuccessStatusCode();
        var order = (await response.Content.ReadFromJsonAsync<Order>())!;

        Assert.Equal(donor.GetProperty("latitude").GetDouble(), order.PickupLatitude);
        Assert.Equal(donor.GetProperty("longitude").GetDouble(), order.PickupLongitude);
    }
    [Fact]
    public async Task RegisteringAsDonor_CreatesCatalogEntryWithTheAccountId()
    {
        var email = $"{Guid.NewGuid():N}@foodshare.test";
        using var register = await client.PostAsJsonAsync(
            "/api/auth/register",
            new RegisterRequest(email, "Str0ng!Pass", "Sunrise Pantry", "Restaurant"));
        register.EnsureSuccessStatusCode();
        var userId = Guid.Parse((await register.Content.ReadFromJsonAsync<RegisterResponse>())!.UserId);

        using var catalog = await client.GetAsync($"/restaurants/{userId}");

        Assert.Equal(HttpStatusCode.OK, catalog.StatusCode);

        using var menu = await client.GetAsync($"/restaurants/{userId}/menu");
        var items = await menu.Content.ReadFromJsonAsync<List<MenuCatalogItem>>();
        Assert.NotEmpty(items!);
        Assert.All(items!, item => Assert.Equal(userId, item.RestaurantId));
    }
    [Fact]
    public async Task RegisteringAsBoth_GivesDonorAndGleanerRoles()
    {
        var email = $"{Guid.NewGuid():N}@foodshare.test";
        using var register = await client.PostAsJsonAsync(
            "/api/auth/register",
            new RegisterRequest(email, "Str0ng!Pass", "Both Roles Co", "Restaurant,Driver"));
        register.EnsureSuccessStatusCode();
        var userId = Guid.Parse((await register.Content.ReadFromJsonAsync<RegisterResponse>())!.UserId);

        using var catalog = await client.GetAsync($"/restaurants/{userId}");
        Assert.Equal(HttpStatusCode.OK, catalog.StatusCode);

        using var login = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, "Str0ng!Pass"));
        var auth = await login.Content.ReadFromJsonAsync<AuthResponse>();
        Assert.Contains("Restaurant", auth!.Roles);
        Assert.Contains("Driver", auth.Roles);
    }

    [Fact]
    public async Task ForgotPassword_ResetCodeChangesThePassword()
    {
        var email = $"{Guid.NewGuid():N}@foodshare.test";
        using var register = await client.PostAsJsonAsync(
            "/api/auth/register",
            new RegisterRequest(email, "Str0ng!Pass", "Forgetful", "User"));
        register.EnsureSuccessStatusCode();

        using var forgot = await client.PostAsJsonAsync("/api/auth/forgot-password", new ForgotPasswordRequest(email));
        forgot.EnsureSuccessStatusCode();
        var code = (await forgot.Content.ReadFromJsonAsync<System.Text.Json.JsonElement>()).GetProperty("resetCode").GetString();
        Assert.False(string.IsNullOrWhiteSpace(code));

        using var bad = await client.PostAsJsonAsync("/api/auth/reset-password", new ResetPasswordRequest(email, "bad-code", "N3w!Passw0rd"));
        Assert.Equal(HttpStatusCode.BadRequest, bad.StatusCode);

        using var reset = await client.PostAsJsonAsync("/api/auth/reset-password", new ResetPasswordRequest(email, code!, "N3w!Passw0rd"));
        Assert.Equal(HttpStatusCode.OK, reset.StatusCode);

        using var oldLogin = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, "Str0ng!Pass"));
        Assert.Equal(HttpStatusCode.Unauthorized, oldLogin.StatusCode);
        using var newLogin = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, "N3w!Passw0rd"));
        Assert.Equal(HttpStatusCode.OK, newLogin.StatusCode);
    }

    [Fact]
    public async Task ForgotPassword_UnknownEmailGetsNoCode()
    {
        using var forgot = await client.PostAsJsonAsync("/api/auth/forgot-password", new ForgotPasswordRequest("nobody@foodshare.test"));
        Assert.Equal(HttpStatusCode.OK, forgot.StatusCode);
        var body = await forgot.Content.ReadFromJsonAsync<System.Text.Json.JsonElement>();
        Assert.Equal(System.Text.Json.JsonValueKind.Null, body.GetProperty("resetCode").ValueKind);
    }

    [Fact]
    public async Task SignedInUser_CanAddGleanerAndDonorRoles()
    {
        var email = $"{Guid.NewGuid():N}@foodshare.test";
        using var register = await client.PostAsJsonAsync(
            "/api/auth/register",
            new RegisterRequest(email, "Str0ng!Pass", "Growing Co", "Driver"));
        register.EnsureSuccessStatusCode();
        var userId = Guid.Parse((await register.Content.ReadFromJsonAsync<RegisterResponse>())!.UserId);

        using var login = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, "Str0ng!Pass"));
        var auth = await login.Content.ReadFromJsonAsync<AuthResponse>();
        client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", auth!.AccessToken);

        using var invalid = await client.PostAsJsonAsync("/api/auth/roles", new AddRoleRequest("Admin"));
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);

        using var add = await client.PostAsJsonAsync("/api/auth/roles", new AddRoleRequest("Restaurant"));
        Assert.Equal(HttpStatusCode.OK, add.StatusCode);

        using var catalog = await client.GetAsync($"/restaurants/{userId}");
        Assert.Equal(HttpStatusCode.OK, catalog.StatusCode);

        using var relogin = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, "Str0ng!Pass"));
        var roles = (await relogin.Content.ReadFromJsonAsync<AuthResponse>())!.Roles;
        Assert.Contains("Driver", roles);
        Assert.Contains("Restaurant", roles);
    }

    [Fact]
    public async Task GleanerAndDonorQueues_LoadForTheirRoles()
    {
        await AuthenticateAsync("Driver");
        using var driverQueue = await client.GetAsync("/api/orders/driver/queue");
        Assert.Equal(HttpStatusCode.OK, driverQueue.StatusCode);

        await AuthenticateAsync("Restaurant");
        using var donorQueue = await client.GetAsync("/api/orders/restaurant/queue");
        Assert.Equal(HttpStatusCode.OK, donorQueue.StatusCode);
    }
    [Fact]
    public async Task GetGleanerQueue_UnknownOrder_ReturnsNotFound()
    {
        await AuthenticateAsync("User");

        using var response = await client.GetAsync($"/api/orders/{Guid.NewGuid()}/gleaner-queue");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private static Order NewOrder() => new(
        Guid.NewGuid(),
        Guid.NewGuid(),
        [],
        OrderStatuses.Created,
        DateTimeOffset.UtcNow,
        0m);

    private async Task<Order> CreateOrderAsync()
    {
        var request = new CreateOrderRequest(
            Guid.NewGuid(),
            [new CreateOrderItemRequest(Guid.NewGuid(), Guid.NewGuid(), "Community Kitchen", "Dairy", 6m, 1)]);

        using var response = await client.PostAsJsonAsync("/api/orders", request);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<Order>())!;
    }

    private async Task<GleanerQueueStatus> GetQueueStatusAsync(Guid orderId)
    {
        using var response = await client.GetAsync($"/api/orders/{orderId}/gleaner-queue");
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<GleanerQueueStatus>())!;
    }

    private async Task AuthenticateAsync(string role)
    {
        var email = $"{Guid.NewGuid():N}@foodshare.test";
        const string password = "Str0ng!Pass";

        using var registerResponse = await client.PostAsJsonAsync(
            "/api/auth/register",
            new RegisterRequest(email, password, Role: role));
        registerResponse.EnsureSuccessStatusCode();

        using var loginResponse = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, password));
        loginResponse.EnsureSuccessStatusCode();

        var auth = await loginResponse.Content.ReadFromJsonAsync<AuthResponse>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth!.AccessToken);
    }
}
