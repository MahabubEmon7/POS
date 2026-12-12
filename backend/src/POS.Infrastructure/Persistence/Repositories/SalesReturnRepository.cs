using Microsoft.EntityFrameworkCore;
using POS.Application.Common.Interfaces;
using POS.Domain.Entities;

namespace POS.Infrastructure.Persistence.Repositories;

public class SalesReturnRepository : GenericRepository<SalesReturn>, ISalesReturnRepository
{
    public SalesReturnRepository(PosDbContext context) : base(context)
    {
    }

    public async Task<IReadOnlyList<SalesReturn>> GetRecentByBranchAsync(
        Guid branchId,
        int take = 50,
        CancellationToken cancellationToken = default)
    {
        return await DbSet
            .AsNoTracking()
            .Include(sr => sr.SalesInvoice)
            .Include(sr => sr.ProcessedByUser)
            .Include(sr => sr.Items)
            .Where(sr => !sr.IsDeleted && sr.BranchId == branchId)
            .OrderByDescending(sr => sr.ReturnedAtUtc)
            .Take(take)
            .ToListAsync(cancellationToken);
    }
}
