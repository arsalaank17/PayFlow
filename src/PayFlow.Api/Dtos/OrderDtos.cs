namespace PayFlow.Api.Dtos;

/// <summary>Incoming payload to create an order.</summary>
public record CreateOrderRequest(string CustomerId, decimal Amount);

/// <summary>Shape we return to clients for an order.</summary>
public record OrderResponse(Guid Id, string CustomerId, decimal Amount, string Status);
