namespace PayFlow.Api.Models;

/// <summary>
/// A payment made against an <see cref="Order"/>. Created when an order is paid.
/// </summary>
public class Payment
{
    public Guid Id { get; set; }

    /// <summary>The order this payment settles.</summary>
    public Guid OrderId { get; set; }

    public decimal Amount { get; set; }

    public PaymentStatus Status { get; set; }

    public DateTime ProcessedAt { get; set; } = DateTime.UtcNow;
}

public enum PaymentStatus
{
    Succeeded,
    Failed
}
