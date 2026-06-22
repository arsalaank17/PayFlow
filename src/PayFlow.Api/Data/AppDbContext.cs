using Microsoft.EntityFrameworkCore;
using PayFlow.Api.Models;

namespace PayFlow.Api.Data;

/// <summary>
/// EF Core database context — the entry point for reading and writing our
/// entities. Each <see cref="DbSet{T}"/> maps to a table.
/// </summary>
public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Order> Orders => Set<Order>();
    public DbSet<Payment> Payments => Set<Payment>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Money: store as fixed-precision decimal(18,2), never a floating-point type.
        modelBuilder.Entity<Order>().Property(o => o.Amount).HasPrecision(18, 2);
        modelBuilder.Entity<Payment>().Property(p => p.Amount).HasPrecision(18, 2);
    }
}
