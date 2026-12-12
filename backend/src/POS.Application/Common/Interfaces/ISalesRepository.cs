using POS.Domain.Entities;

namespace POS.Application.Common.Interfaces;

public interface ISalesRepository : IGenericRepository<SalesInvoice>
{
    Task<SalesInvoice?> GetByIdWithDetailsAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<SalesInvoice>> GetRecentByBranchAsync(Guid branchId, int take = 50, CancellationToken cancellationToken = default);
    Task<decimal> GetNetCashSalesForShiftAsync(Guid shiftId, CancellationToken cancellationToken = default);
}
