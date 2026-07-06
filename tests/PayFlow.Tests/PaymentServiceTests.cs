using Microsoft.EntityFrameworkCore;
using PayFlow.Api.Data;
using PayFlow.Api.Models;
using PayFlow.Api.Services;

namespace PayFlow.Tests;

/// <summary>
/// Unit tests for the idempotency behaviour of <see cref="PaymentService"/>.
/// No real infrastructure: EF Core's in-memory provider stands in for MySQL and
/// a fake store stands in for DynamoDB, so these run fast and anywhere.
/// </summary>
public class PaymentServiceTests
{
    private static AppDbContext NewInMemoryDb() =>
        new(new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options);

    private static async Task<Order> SeedOrderAsync(AppDbContext db, decimal amount = 20m)
    {
        var order = new Order { Id = Guid.NewGuid(), CustomerId = "c1", Amount = amount };
        db.Orders.Add(order);
        await db.SaveChangesAsync();
        return order;
    }

    [Fact]
    public async Task Same_key_twice_charges_once()
    {
        await using var db = NewInMemoryDb();
        var order = await SeedOrderAsync(db);
        var service = new PaymentService(db, new FakeIdempotencyStore());

        var first = await service.ProcessAsync(order.Id, "key-1");
        var second = await service.ProcessAsync(order.Id, "key-1");

        // Same result returned, and only one payment ever recorded.
        Assert.Equal(first.PaymentId, second.PaymentId);
        Assert.Single(db.Payments);
    }

    [Fact]
    public async Task Different_keys_each_charge()
    {
        await using var db = NewInMemoryDb();
        var order1 = await SeedOrderAsync(db, 20m);
        var order2 = await SeedOrderAsync(db, 30m);
        var service = new PaymentService(db, new FakeIdempotencyStore());

        await service.ProcessAsync(order1.Id, "key-A");
        await service.ProcessAsync(order2.Id, "key-B");

        Assert.Equal(2, await db.Payments.CountAsync());
    }

    [Fact]
    public async Task Paying_marks_the_order_paid()
    {
        await using var db = NewInMemoryDb();
        var order = await SeedOrderAsync(db);
        var service = new PaymentService(db, new FakeIdempotencyStore());

        await service.ProcessAsync(order.Id, "key-1");

        var reloaded = await db.Orders.FindAsync(order.Id);
        Assert.Equal(OrderStatus.Paid, reloaded!.Status);
    }

    [Fact]
    public async Task Paying_an_unknown_order_throws()
    {
        await using var db = NewInMemoryDb();
        var service = new PaymentService(db, new FakeIdempotencyStore());

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.ProcessAsync(Guid.NewGuid(), "key-1"));
    }
}
