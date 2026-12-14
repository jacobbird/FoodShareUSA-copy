namespace FoodShareUSA.Models;

public sealed record SupabaseAuthExchangeRequest(string AccessToken, string? Role = null);
