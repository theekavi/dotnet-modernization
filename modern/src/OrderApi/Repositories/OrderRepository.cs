using Microsoft.EntityFrameworkCore;
using OrderApi.Models;

namespace OrderApi.Repositories;

public interface IOrderRepository
{
    Task<Order?> GetByIdAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<Order>> ListRecentAsync(int limit, CancellationToken ct);
    Task AddAsync(Order order, CancellationToken ct);
}

public sealed class OrderRepository(AppDbContext db) : IOrderRepository
{
    public Task<Order?> GetByIdAsync(Guid id, CancellationToken ct) =>
        db.Orders
          .Include(o => o.Items)
          .AsNoTracking()
          .FirstOrDefaultAsync(o => o.Id == id, ct);

    public async Task<IReadOnlyList<Order>> ListRecentAsync(int limit, CancellationToken ct) =>
        await db.Orders
                .Include(o => o.Items)
                .AsNoTracking()
                .OrderByDescending(o => o.CreatedAt)
                .Take(limit)
                .ToListAsync(ct);

    public Task AddAsync(Order order, CancellationToken ct)
    {
        db.Orders.Add(order);
        return db.SaveChangesAsync(ct);
    }
}
