using PayFlow.Api.Dtos;

namespace PayFlow.Api.Services;

public interface IOrderService
{
    Task<OrderResponse> CreateAsync(CreateOrderRequest request);
    Task<OrderResponse?> GetAsync(Guid id);
    Task<IReadOnlyList<OrderResponse>> ListAsync();
}
