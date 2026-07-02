using Microsoft.AspNetCore.Mvc;
using PayFlow.Api.Services;

namespace PayFlow.Api.Controllers;

[ApiController]
[Route("orders/{orderId:guid}/payments")]
public class PaymentsController : ControllerBase
{
    private readonly IPaymentService _payments;

    public PaymentsController(IPaymentService payments) => _payments = payments;

    /// <summary>
    /// Pay for an order. Requires an Idempotency-Key header; repeating the same
    /// key returns the original payment without charging again.
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> Pay(
        Guid orderId,
        [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey)
    {
        if (string.IsNullOrWhiteSpace(idempotencyKey))
            return BadRequest("Idempotency-Key header is required.");

        try
        {
            var result = await _payments.ProcessAsync(orderId, idempotencyKey);
            return Ok(result);
        }
        catch (InvalidOperationException)
        {
            return NotFound($"Order {orderId} not found.");
        }
    }
}
