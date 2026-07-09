using PayFlow.Api.Dtos;

namespace PayFlow.Api.Services;

public interface IPaymentService
{
    /// <summary>
    /// Pays for an order. Safe to call repeatedly with the same idempotency key:
    /// only the first call charges, later calls return the original result.
    /// </summary>
    Task<PaymentResult> ProcessAsync(Guid orderId, string idempotencyKey);
}
