using POS.Domain.Entities;

namespace POS.Application.Common.Interfaces;

public interface IUnitRepository : IGenericRepository<Unit>
{
    Task<IReadOnlyList<Unit>> GetActiveAsync(CancellationToken cancellationToken = default);
}
