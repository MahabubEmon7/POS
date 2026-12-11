using POS.Domain.Entities;

namespace POS.Application.Common.Interfaces;

public interface IPurchaseRepository : IGenericRepository<Purchase>
{
    Task<IReadOnlyList<Purchase>> GetRecentAsync(int take = 50, CancellationToken cancellationToken = default);
    Task<Purchase?> GetByIdWithDetailsAsync(Guid id, CancellationToken cancellationToken = default);
}
