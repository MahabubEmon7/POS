using POS.Domain.Entities;

namespace POS.Application.Common.Interfaces;

public interface ISalesReturnRepository : IGenericRepository<SalesReturn>
{
    Task<IReadOnlyList<SalesReturn>> GetRecentByBranchAsync(
        Guid branchId,
        int take = 50,
        CancellationToken cancellationToken = default);
}
