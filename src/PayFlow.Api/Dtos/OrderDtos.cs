using System.ComponentModel.DataAnnotations;

namespace PayFlow.Api.Dtos;

/// <summary>Incoming payload to create an order.</summary>
public record CreateOrderRequest(
    [Required] string CustomerId,
    [Range(0.01, 1_000_000, ErrorMessage = "Amount must be greater than 0.")] decimal Amount);

/// <summary>Shape we return to clients for an order.</summary>
public record OrderResponse(Guid Id, string CustomerId, decimal Amount, string Status);
