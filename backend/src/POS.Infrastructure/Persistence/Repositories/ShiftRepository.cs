using Microsoft.EntityFrameworkCore;
using POS.Application.Common.Interfaces;
using POS.Domain.Entities;
using POS.Domain.Enums;

namespace POS.Infrastructure.Persistence.Repositories;

public class ShiftRepository : GenericRepository<Shift>, IShiftRepository
{
    public ShiftRepository(PosDbContext context) : base(context)
    {
    }

    public async Task<Shift?> GetOpenShiftForUserAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        return await DbSet
            .Include(s => s.CashierUser)
            .Where(s => !s.IsDeleted && s.CashierUserId == userId && s.Status == ShiftStatus.Open)
            .OrderByDescending(s => s.OpenedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<Shift?> GetByIdWithDetailsAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return await DbSet
            .AsNoTracking()
            .Include(s => s.CashierUser)
            .Where(s => !s.IsDeleted)
            .FirstOrDefaultAsync(s => s.Id == id, cancellationToken);
    }

    public async Task<IReadOnlyList<Shift>> GetRecentByBranchAsync(
        Guid branchId,
        int take = 30,
        CancellationToken cancellationToken = default)
    {
        return await DbSet
            .AsNoTracking()
            .Include(s => s.CashierUser)
            .Where(s => !s.IsDeleted && s.BranchId == branchId)
            .OrderByDescending(s => s.OpenedAtUtc)
            .Take(take)
            .ToListAsync(cancellationToken);
    }
}
