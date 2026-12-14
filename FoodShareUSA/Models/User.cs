namespace FoodShareUSA.Models;

public sealed record User(
    Guid Id,
    string Email,
    string DisplayName,
    Address? Address = null);
