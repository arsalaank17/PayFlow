using System.Text.Json;
using PayFlow.Api.Data;
using PayFlow.Api.Dtos;
using PayFlow.Api.Models;

namespace PayFlow.Api.Services;

public class PaymentService : IPaymentService
{
    private readonly AppDbContext _db;
    private readonly IIdempotencyStore _idempotency;

    public PaymentService(AppDbContext db, IIdempotencyStore idempotency)
    {
        _db = db;
        _idempotency = idempotency;
    }

    public async Task<PaymentResult> ProcessAsync(Guid orderId, string idempotencyKey)
    {
        // Already handled this key? Return the stored result instead of charging again.
        var cached = await _idempotency.GetAsync(idempotencyKey);
        if (cached is not null)
            return JsonSerializer.Deserialize<PaymentResult>(cached)!;

        var order = await _db.Orders.FindAsync(orderId)
            ?? throw new InvalidOperationException($"Order {orderId} not found");

        var payment = new Payment
        {
            Id = Guid.NewGuid(),
            OrderId = order.Id,
            Amount = order.Amount,
            Status = PaymentStatus.Succeeded
        };

        _db.Payments.Add(payment);
        order.Status = OrderStatus.Paid;
        await _db.SaveChangesAsync();

        var result = new PaymentResult(payment.Id, order.Id, payment.Status.ToString());
        await _idempotency.SaveAsync(idempotencyKey, JsonSerializer.Serialize(result));
        return result;
    }
}
