namespace FoodShareUSA.Models;

public sealed record Restaurant(
    Guid Id,
    string Name,
    string Description,
    string Address,
    string Availability);
