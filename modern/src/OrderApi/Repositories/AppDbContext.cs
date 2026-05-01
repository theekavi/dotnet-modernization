using Microsoft.EntityFrameworkCore;
using OrderApi.Models;

namespace OrderApi.Repositories;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Order>(e =>
        {
            e.HasKey(o => o.Id);
            e.Property(o => o.CustomerEmail).IsRequired().HasMaxLength(255);
            e.Property(o => o.Status).HasConversion<string>().HasMaxLength(32);
            e.HasMany(o => o.Items)
             .WithOne()
             .HasForeignKey(i => i.OrderId)
             .OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(o => o.CustomerEmail);
            e.HasIndex(o => o.CreatedAt);
        });

        b.Entity<OrderItem>(e =>
        {
            e.HasKey(i => i.Id);
            e.Property(i => i.Sku).IsRequired().HasMaxLength(64);
            e.Property(i => i.UnitPrice).HasPrecision(12, 2);
        });
    }
}
