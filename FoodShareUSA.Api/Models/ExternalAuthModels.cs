namespace FoodShareUSA.Api.Models;

public sealed record SupabaseAuthExchangeRequest(string AccessToken, string? Role = null);

public sealed record SupabaseUserInfo(string Id, string Email, string? DisplayName, string Provider);
