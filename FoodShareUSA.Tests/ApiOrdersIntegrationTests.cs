using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FoodShareUSA.Api.Models;

namespace FoodShareUSA.Tests;

public sealed class ApiOrdersIntegrationTests : IClassFixture<ApiWebApplicationFactory>
{
    private readonly HttpClient client;

    public ApiOrdersIntegrationTests(ApiWebApplicationFactory factory)
    {
        client = factory.CreateClient();
    }

    [Fact]
    public async Task PostOrders_ReturnsCreatedLocationAndPersistedOrder()
    {
        var accountId = await AuthenticateAsync("User");
        var userId = Guid.NewGuid();
        var request = new CreateOrderRequest(
            userId,
            [
                new CreateOrderItemRequest(
                    Guid.NewGuid(),
                    Guid.NewGuid(),
                    "Community Kitchen",
                    "Family Meal",
                    12.50m,
                    2),
                new CreateOrderItemRequest(
                    Guid.NewGuid(),
                    Guid.NewGuid(),
                    "Community Kitchen",
                    "Fruit Box",
                    4m,
                    1)
            ]);

        using var response = await client.PostAsJsonAsync("/api/orders", request);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(response.Headers.Location);
        Assert.Matches(@"^/api/orders/[0-9a-fA-F-]+$", response.Headers.Location!.OriginalString);

        var created = await response.Content.ReadFromJsonAsync<Order>();
        Assert.NotNull(created);
        Assert.Equal(accountId, created.UserId);
        Assert.NotEqual(userId, created.UserId);
        Assert.Equal(2, created.Items.Count);
        Assert.Equal(29m, created.TotalPrice);
        Assert.Equal(PaymentStatuses.Pending, created.PaymentStatus);

        using var getResponse = await client.GetAsync(response.Headers.Location);
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);

        var persisted = await getResponse.Content.ReadFromJsonAsync<Order>();
        Assert.NotNull(persisted);
        Assert.Equal(created.Id, persisted.Id);
        Assert.Equal(created.TotalPrice, persisted.TotalPrice);
    }

    [Fact]
    public async Task PostOrders_WithInvalidItem_ReturnsBadRequest()
    {
        await AuthenticateAsync("User");
        var request = new CreateOrderRequest(
            Guid.NewGuid(),
            [new CreateOrderItemRequest(
                Guid.NewGuid(),
                Guid.NewGuid(),
                "Community Kitchen",
                "Invalid Meal",
                5m,
                0)]);

        using var response = await client.PostAsJsonAsync("/api/orders", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task PostOrders_WithCustomerIdAndMinimalItems_ReturnsCreatedOrder()
    {
        await AuthenticateAsync("User");
        var customerId = 1234;
        var menuItemId = Guid.NewGuid();
        var request = new
        {
            CustomerId = customerId,
            Items = new[]
            {
                new
                {
                    MenuItemId = menuItemId,
                    Name = "Produce Box",
                    Quantity = 2,
                    UnitPrice = 8.75m
                }
            }
        };

        using var response = await client.PostAsJsonAsync("/api/orders", request);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<Order>();

        Assert.NotNull(created);
        Assert.Equal(customerId, created.CustomerId);
        Assert.Single(created.Items);
        Assert.Equal(menuItemId, created.Items[0].MenuItemId);
        Assert.Equal("Produce Box", created.Items[0].Name);
        Assert.Equal(2, created.Items[0].Quantity);
        Assert.Equal(17.50m, created.TotalPrice);
    }

    [Fact]
    public async Task GetUserOrders_ReturnsOrdersForRequestedUser()
    {
        var userId = await AuthenticateAsync("User");
        var request = new CreateOrderRequest(
            userId,
            [new CreateOrderItemRequest(
                Guid.NewGuid(),
                Guid.NewGuid(),
                "Community Kitchen",
                "Meal",
                6m,
                1)]);

        using var createResponse = await client.PostAsJsonAsync("/api/orders", request);
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);

        using var response = await client.GetAsync($"/api/users/{userId}/orders");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var orders = await response.Content.ReadFromJsonAsync<Order[]>();
        Assert.NotNull(orders);
        Assert.Contains(orders, order => order.UserId == userId);
    }

    [Fact]
    public async Task UpdateOrderStatus_ReturnsUpdatedOrder()
    {
        var restaurantId = await AuthenticateAsync("Restaurant");
        var userId = Guid.NewGuid();
        var request = new CreateOrderRequest(
            userId,
            [new CreateOrderItemRequest(
                restaurantId,
                Guid.NewGuid(),
                "Community Kitchen",
                "Meal",
                6m,
                1)]);

        using var createResponse = await client.PostAsJsonAsync("/api/orders", request);
        var created = await createResponse.Content.ReadFromJsonAsync<Order>();
        Assert.NotNull(created);

        using var response = await client.PutAsJsonAsync(
            $"/api/orders/{created.Id}/status",
            new UpdateOrderStatusRequest(OrderStatuses.AcceptedByRestaurant));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var updated = await response.Content.ReadFromJsonAsync<Order>();
        Assert.NotNull(updated);
        Assert.Equal(OrderStatuses.AcceptedByRestaurant, updated.Status);
    }

    [Fact]
    public async Task DriverAcceptAndComplete_TransitionsOrderToCompleted()
    {
        var restaurantId = await AuthenticateAsync("Restaurant");
        var userId = Guid.NewGuid();
        var request = new CreateOrderRequest(
            userId,
            [new CreateOrderItemRequest(
                restaurantId,
                Guid.NewGuid(),
                "Community Kitchen",
                "Meal",
                6m,
                1)]);

        using var createResponse = await client.PostAsJsonAsync("/api/orders", request);
        var created = await createResponse.Content.ReadFromJsonAsync<Order>();
        Assert.NotNull(created);

        using var acceptAtRestaurantResponse = await client.PutAsJsonAsync(
            $"/api/orders/{created.Id}/status",
            new UpdateOrderStatusRequest(OrderStatuses.AcceptedByRestaurant));
        Assert.Equal(HttpStatusCode.OK, acceptAtRestaurantResponse.StatusCode);
        using var restaurantUpdateResponse = await client.PutAsJsonAsync(
            $"/api/orders/{created.Id}/status",
            new UpdateOrderStatusRequest(OrderStatuses.ReadyForPickup));
        Assert.Equal(HttpStatusCode.OK, restaurantUpdateResponse.StatusCode);

        await AuthenticateAsync("Driver");
        using var acceptResponse = await client.PostAsync($"/api/orders/{created.Id}/accept", content: null);
        Assert.Equal(HttpStatusCode.OK, acceptResponse.StatusCode);
        var accepted = await acceptResponse.Content.ReadFromJsonAsync<Order>();
        Assert.NotNull(accepted);
        Assert.Equal(OrderStatuses.InTransit, accepted.Status);
        Assert.NotNull(accepted.DriverAssignment);

        using var completeResponse = await client.PostAsync($"/api/orders/{created.Id}/complete", content: null);
        Assert.Equal(HttpStatusCode.OK, completeResponse.StatusCode);

        var completed = await completeResponse.Content.ReadFromJsonAsync<Order>();
        Assert.NotNull(completed);
        Assert.Equal(OrderStatuses.Completed, completed.Status);
    }

    [Fact]
    public async Task UpdateOrderStatus_WithInvalidTransition_ReturnsBadRequest()
    {
        var restaurantId = await AuthenticateAsync("Restaurant");
        var userId = Guid.NewGuid();
        var request = new CreateOrderRequest(
            userId,
            [new CreateOrderItemRequest(
                restaurantId,
                Guid.NewGuid(),
                "Community Kitchen",
                "Meal",
                6m,
                1)]);

        using var createResponse = await client.PostAsJsonAsync("/api/orders", request);
        var created = await createResponse.Content.ReadFromJsonAsync<Order>();
        Assert.NotNull(created);

        using var response = await client.PutAsJsonAsync(
            $"/api/orders/{created.Id}/status",
            new UpdateOrderStatusRequest(OrderStatuses.InTransit));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task GetOrderDetail_ForUnknownOrder_ReturnsNotFound()
    {
        await AuthenticateAsync("User");
        using var response = await client.GetAsync($"/api/orders/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task UpdateOrderStatus_WithEmptyStatus_ReturnsBadRequest()
    {
        await AuthenticateAsync("Restaurant");
        using var response = await client.PutAsJsonAsync(
            $"/api/orders/{Guid.NewGuid()}/status",
            new UpdateOrderStatusRequest(" "));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task ProcessPayment_StubAuthorizesAndPersistsPaymentStatus()
    {
        var order = await CreateTestOrderAsync();
        await AuthenticateAsync("Restaurant");
        var idempotencyKey = $"payment-{Guid.NewGuid():N}";
        using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/orders/{order.Id}/payment")
        {
            Content = JsonContent.Create(new ProcessPaymentRequest("Stub"))
        };
        request.Headers.Add("Idempotency-Key", idempotencyKey);

        using var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var payment = await response.Content.ReadFromJsonAsync<PaymentResult>();
        Assert.NotNull(payment);
        Assert.Equal(order.Id, payment.OrderId);
        Assert.Equal(PaymentStatuses.Authorized, payment.Status);

        var persisted = await client.GetFromJsonAsync<Order>($"/api/orders/{order.Id}");
        Assert.NotNull(persisted);
        Assert.Equal(PaymentStatuses.Authorized, persisted.PaymentStatus);
    }

    [Fact]
    public async Task ProcessPayment_WithSameIdempotencyKey_ReturnsOriginalPayment()
    {
        var order = await CreateTestOrderAsync();
        await AuthenticateAsync("Restaurant");
        var idempotencyKey = $"payment-{Guid.NewGuid():N}";

        var first = await SendPaymentAsync(order.Id, idempotencyKey);
        var second = await SendPaymentAsync(order.Id, idempotencyKey);

        Assert.Equal(HttpStatusCode.OK, first.ResponseStatusCode);
        Assert.Equal(HttpStatusCode.OK, second.ResponseStatusCode);
        Assert.NotNull(first.Payment);
        Assert.NotNull(second.Payment);
        Assert.Equal(first.Payment.PaymentId, second.Payment.PaymentId);
        Assert.Equal(first.Payment.ProcessedAt, second.Payment.ProcessedAt);
    }

    [Fact]
    public async Task ProcessPayment_RequiresIdempotencyKey()
    {
        var order = await CreateTestOrderAsync();
        await AuthenticateAsync("Restaurant");

        using var response = await client.PostAsJsonAsync(
            $"/api/orders/{order.Id}/payment",
            new ProcessPaymentRequest("Stub"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task ProcessPayment_RejectsUnsupportedPaymentMethod()
    {
        var order = await CreateTestOrderAsync();
        await AuthenticateAsync("Restaurant");
        using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/orders/{order.Id}/payment")
        {
            Content = JsonContent.Create(new ProcessPaymentRequest("Card"))
        };
        request.Headers.Add("Idempotency-Key", $"payment-{Guid.NewGuid():N}");

        using var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private async Task<Order> CreateTestOrderAsync()
    {
        await AuthenticateAsync("User");
        var response = await client.PostAsJsonAsync("/api/orders", new CreateOrderRequest(
            Guid.NewGuid(),
            [new CreateOrderItemRequest(
                Guid.NewGuid(),
                Guid.NewGuid(),
                "Community Kitchen",
                "Meal",
                6m,
                1)]));
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<Order>())!;
    }

    private async Task<(HttpStatusCode ResponseStatusCode, PaymentResult? Payment)> SendPaymentAsync(
        Guid orderId,
        string idempotencyKey)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/orders/{orderId}/payment")
        {
            Content = JsonContent.Create(new ProcessPaymentRequest("Stub"))
        };
        request.Headers.Add("Idempotency-Key", idempotencyKey);
        using var response = await client.SendAsync(request);
        return (response.StatusCode, await response.Content.ReadFromJsonAsync<PaymentResult>());
    }

    private async Task<Guid> AuthenticateAsync(string role)
    {
        var email = $"{Guid.NewGuid():N}@foodshare.test";
        const string password = "Str0ng!Pass";

        using var registerResponse = await client.PostAsJsonAsync(
            "/api/auth/register",
            new RegisterRequest(email, password, Role: role));
        registerResponse.EnsureSuccessStatusCode();

        using var loginResponse = await client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginRequest(email, password));
        loginResponse.EnsureSuccessStatusCode();

        var auth = await loginResponse.Content.ReadFromJsonAsync<AuthResponse>();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", auth!.AccessToken);
        return Guid.Parse((await registerResponse.Content.ReadFromJsonAsync<RegisterResponse>())!.UserId);
    }
}
