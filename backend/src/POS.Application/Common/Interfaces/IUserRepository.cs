using POS.Domain.Entities;

namespace POS.Application.Common.Interfaces;

/// <summary>
/// Specific repository for user queries including Role and Branch details.
/// </summary>
public interface IUserRepository : IGenericRepository<User>
{
    Task<User?> GetByUsernameOrEmailAsync(string identifier, CancellationToken cancellationToken = default);
    Task<User?> GetByIdWithDetailsAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<User>> GetAllWithDetailsAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<User>> GetActiveBranchUsersAsync(Guid branchId, CancellationToken cancellationToken = default);
}
