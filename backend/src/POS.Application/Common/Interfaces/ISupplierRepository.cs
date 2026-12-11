using POS.Domain.Entities;

namespace POS.Application.Common.Interfaces;

public interface ISupplierRepository : IGenericRepository<Supplier>
{
    Task<IReadOnlyList<Supplier>> GetActiveAsync(CancellationToken cancellationToken = default);
}
