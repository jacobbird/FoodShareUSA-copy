namespace FoodShareUSA.Api.Services;

public sealed class OrderValidationException(string message) : Exception(message);
