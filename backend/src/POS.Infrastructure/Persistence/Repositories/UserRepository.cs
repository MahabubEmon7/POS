using Microsoft.EntityFrameworkCore;
using POS.Application.Common.Interfaces;
using POS.Domain.Entities;

namespace POS.Infrastructure.Persistence.Repositories;

/// <summary>
/// Specific repository implementation for <see cref="User"/>.
/// </summary>
public class UserRepository : GenericRepository<User>, IUserRepository
{
    public UserRepository(PosDbContext context) : base(context)
    {
    }

    public async Task<User?> GetByUsernameOrEmailAsync(
        string identifier,
        CancellationToken cancellationToken = default)
    {
        var normalized = identifier.Trim().ToLowerInvariant();
        return await DbSet
            .AsNoTracking()
            .Include(u => u.Role)
            .Include(u => u.Branch)
            .Where(u => !u.IsDeleted)
            .FirstOrDefaultAsync(
                u => u.Username.ToLower() == normalized || u.Email.ToLower() == normalized,
                cancellationToken);
    }

    public async Task<User?> GetByIdWithDetailsAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return await DbSet
            .AsNoTracking()
            .Include(u => u.Role)
            .Include(u => u.Branch)
            .Where(u => !u.IsDeleted)
            .FirstOrDefaultAsync(u => u.Id == id, cancellationToken);
    }

    public async Task<IReadOnlyList<User>> GetAllWithDetailsAsync(
        CancellationToken cancellationToken = default)
    {
        return await DbSet
            .AsNoTracking()
            .Include(u => u.Role)
            .Include(u => u.Branch)
            .Where(u => !u.IsDeleted)
            .OrderBy(u => u.FullName)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<User>> GetActiveBranchUsersAsync(
        Guid branchId,
        CancellationToken cancellationToken = default)
    {
        return await DbSet
            .AsNoTracking()
            .Include(u => u.Role)
            .Include(u => u.Branch)
            .Where(u => !u.IsDeleted && u.BranchId == branchId)
            .OrderBy(u => u.FullName)
            .ToListAsync(cancellationToken);
    }
}
