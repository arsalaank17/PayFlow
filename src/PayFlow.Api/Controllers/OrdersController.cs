using Microsoft.AspNetCore.Mvc;
using PayFlow.Api.Dtos;
using PayFlow.Api.Services;

namespace PayFlow.Api.Controllers;

[ApiController]
[Route("orders")]
public class OrdersController : ControllerBase
{
    private readonly IOrderService _orders;

    public OrdersController(IOrderService orders) => _orders = orders;

    /// <summary>Create a new order.</summary>
    [HttpPost]
    public async Task<IActionResult> Create(CreateOrderRequest request)
    {
        var order = await _orders.CreateAsync(request);
        // 201 Created + a Location header pointing at the new resource.
        return CreatedAtAction(nameof(Get), new { id = order.Id }, order);
    }

    /// <summary>Fetch a single order by id.</summary>
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id)
    {
        var order = await _orders.GetAsync(id);
        return order is null ? NotFound() : Ok(order);
    }

    /// <summary>List all orders, newest first.</summary>
    [HttpGet]
    public async Task<IActionResult> List()
    {
        var orders = await _orders.ListAsync();
        return Ok(orders);
    }
}
