namespace PayFlow.Api.Dtos;

/// <summary>Result of paying for an order.</summary>
public record PaymentResult(Guid PaymentId, Guid OrderId, string Status);
