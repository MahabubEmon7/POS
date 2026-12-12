using Microsoft.EntityFrameworkCore;
using POS.Application.Common.Interfaces;
using POS.Domain.Entities;

namespace POS.Infrastructure.Persistence.Repositories;

public class BranchStockRepository : GenericRepository<BranchStock>, IBranchStockRepository
{
    public BranchStockRepository(PosDbContext context) : base(context)
    {
    }

    public async Task<BranchStock?> GetAsync(
        Guid branchId,
        Guid productId,
        CancellationToken cancellationToken = default)
    {
        return await DbSet
            .Where(bs => !bs.IsDeleted && bs.BranchId == branchId && bs.ProductId == productId)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<Dictionary<Guid, BranchStock>> GetBranchStockMapAsync(
        Guid branchId,
        CancellationToken cancellationToken = default)
    {
        return await DbSet
            .AsNoTracking()
            .Where(bs => !bs.IsDeleted && bs.BranchId == branchId)
            .ToDictionaryAsync(bs => bs.ProductId, cancellationToken);
    }
}
