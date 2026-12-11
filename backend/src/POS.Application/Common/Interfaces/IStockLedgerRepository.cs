using POS.Domain.Entities;

namespace POS.Application.Common.Interfaces;

public interface IStockLedgerRepository : IGenericRepository<StockLedger>
{
    Task<IReadOnlyList<StockLedger>> GetRecentAsync(
        Guid? productId = null,
        int take = 100,
        CancellationToken cancellationToken = default);
}
