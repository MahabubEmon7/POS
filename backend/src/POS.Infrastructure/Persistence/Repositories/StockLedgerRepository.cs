using Microsoft.EntityFrameworkCore;
using POS.Application.Common.Interfaces;
using POS.Domain.Entities;

namespace POS.Infrastructure.Persistence.Repositories;

public class StockLedgerRepository : GenericRepository<StockLedger>, IStockLedgerRepository
{
    public StockLedgerRepository(PosDbContext context) : base(context)
    {
    }

    public async Task<IReadOnlyList<StockLedger>> GetRecentAsync(
        Guid? productId = null,
        int take = 100,
        CancellationToken cancellationToken = default)
    {
        var query = DbSet
            .AsNoTracking()
            .Include(sl => sl.Product)
            .Include(sl => sl.CreatedByUser)
            .Where(sl => !sl.IsDeleted);

        if (productId.HasValue)
        {
            query = query.Where(sl => sl.ProductId == productId.Value);
        }

        return await query
            .OrderByDescending(sl => sl.CreatedAtUtc)
            .Take(take)
            .ToListAsync(cancellationToken);
    }
}
