namespace FoodShareUSA.Api.Models;

public sealed class MinimalOrder
{
    public int Id { get; set; }

    public Guid PublicId { get; set; }

    public int CustomerId { get; set; }

    public decimal Total { get; set; }

    public string Status { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }

    public ICollection<OrderItem> Items { get; set; } = new List<OrderItem>();
}
