using POS.Domain.Entities;

namespace POS.Application.Common.Interfaces;

public interface IShiftRepository : IGenericRepository<Shift>
{
    Task<Shift?> GetOpenShiftForUserAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<Shift?> GetByIdWithDetailsAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Shift>> GetRecentByBranchAsync(Guid branchId, int take = 30, CancellationToken cancellationToken = default);
}
