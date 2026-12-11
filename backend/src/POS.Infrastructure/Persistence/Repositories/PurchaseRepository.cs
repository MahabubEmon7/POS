using Microsoft.EntityFrameworkCore;
using POS.Application.Common.Interfaces;
using POS.Domain.Entities;

namespace POS.Infrastructure.Persistence.Repositories;

public class PurchaseRepository : GenericRepository<Purchase>, IPurchaseRepository
{
    public PurchaseRepository(PosDbContext context) : base(context)
    {
    }

    public async Task<IReadOnlyList<Purchase>> GetRecentAsync(
        int take = 50,
        CancellationToken cancellationToken = default)
    {
        return await DbSet
            .AsNoTracking()
            .Include(p => p.Supplier)
            .Include(p => p.ReceivedByUser)
            .Include(p => p.Items)
                .ThenInclude(i => i.Product)
            .Where(p => !p.IsDeleted)
            .OrderByDescending(p => p.PurchaseDateUtc)
            .Take(take)
            .ToListAsync(cancellationToken);
    }

    public async Task<Purchase?> GetByIdWithDetailsAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return await DbSet
            .AsNoTracking()
            .Include(p => p.Supplier)
            .Include(p => p.ReceivedByUser)
            .Include(p => p.Items)
                .ThenInclude(i => i.Product)
            .Where(p => !p.IsDeleted)
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
    }
}
