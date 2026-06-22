namespace PayFlow.Api.Models;

/// <summary>
/// A customer order. This is the aggregate we create first and then pay for.
/// </summary>
public class Order
{
    public Guid Id { get; set; }

    /// <summary>Identifier of the customer who placed the order.</summary>
    public string CustomerId { get; set; } = default!;

    /// <summary>Total amount to be charged. Stored with fixed precision (see AppDbContext).</summary>
    public decimal Amount { get; set; }

    public OrderStatus Status { get; set; } = OrderStatus.Pending;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public enum OrderStatus
{
    Pending,
    Paid,
    Cancelled
}
