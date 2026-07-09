using Microsoft.EntityFrameworkCore;
using PayFlow.Api.Data;
using PayFlow.Api.Dtos;
using PayFlow.Api.Models;

namespace PayFlow.Api.Services;

public class OrderService : IOrderService
{
    private readonly AppDbContext _db;

    public OrderService(AppDbContext db) => _db = db;

    public async Task<OrderResponse> CreateAsync(CreateOrderRequest request)
    {
        var order = new Order
        {
            Id = Guid.NewGuid(),
            CustomerId = request.CustomerId,
            Amount = request.Amount
        };

        _db.Orders.Add(order);
        await _db.SaveChangesAsync();

        return Map(order);
    }

    public async Task<OrderResponse?> GetAsync(Guid id)
    {
        var order = await _db.Orders.AsNoTracking().FirstOrDefaultAsync(o => o.Id == id);
        return order is null ? null : Map(order);
    }

    public async Task<IReadOnlyList<OrderResponse>> ListAsync()
    {
        var orders = await _db.Orders
            .AsNoTracking()
            .OrderByDescending(o => o.CreatedAt)
            .ToListAsync();

        // Map after materialising; Map() can't be translated to SQL.
        return orders.Select(Map).ToList();
    }

    private static OrderResponse Map(Order o) =>
        new(o.Id, o.CustomerId, o.Amount, o.Status.ToString());
}
