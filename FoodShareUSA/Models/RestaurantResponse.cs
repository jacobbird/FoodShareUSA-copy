namespace FoodShareUSA.Models;

public sealed record RestaurantResponse(
    IReadOnlyList<Restaurant> Restaurants);
