using PayFlow.Api.Dtos;

namespace PayFlow.Api.Services;

/// <summary>
/// Business operations for orders. Controllers depend on this interface, not on
/// the concrete implementation, which keeps them thin and makes the logic
/// testable in isolation.
/// </summary>
public interface IOrderService
{
    Task<OrderResponse> CreateAsync(CreateOrderRequest request);
    Task<OrderResponse?> GetAsync(Guid id);
    Task<IReadOnlyList<OrderResponse>> ListAsync();
}
