using POS.Domain.Entities;

namespace POS.Application.Common.Interfaces;

public interface IBranchStockRepository : IGenericRepository<BranchStock>
{
    Task<BranchStock?> GetAsync(Guid branchId, Guid productId, CancellationToken cancellationToken = default);
    Task<Dictionary<Guid, BranchStock>> GetBranchStockMapAsync(Guid branchId, CancellationToken cancellationToken = default);
}
