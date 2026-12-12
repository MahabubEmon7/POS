using Microsoft.EntityFrameworkCore;
using POS.Application.Common.Interfaces;
using POS.Domain.Entities;
using POS.Domain.Enums;

namespace POS.Infrastructure.Persistence.Repositories;

public class SalesRepository : GenericRepository<SalesInvoice>, ISalesRepository
{
    public SalesRepository(PosDbContext context) : base(context)
    {
    }

    public async Task<SalesInvoice?> GetByIdWithDetailsAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return await DbSet
            .AsNoTracking()
            .Include(si => si.Branch)
            .Include(si => si.Shift)
            .Include(si => si.CashierUser)
            .Include(si => si.Items)
            .Include(si => si.Payments)
            .Where(si => !si.IsDeleted)
            .FirstOrDefaultAsync(si => si.Id == id, cancellationToken);
    }

    public async Task<IReadOnlyList<SalesInvoice>> GetRecentByBranchAsync(
        Guid branchId,
        int take = 50,
        CancellationToken cancellationToken = default)
    {
        return await DbSet
            .AsNoTracking()
            .Include(si => si.Branch)
            .Include(si => si.Shift)
            .Include(si => si.CashierUser)
            .Include(si => si.Items)
            .Include(si => si.Payments)
            .Where(si => !si.IsDeleted && si.BranchId == branchId)
            .OrderByDescending(si => si.SoldAtUtc)
            .Take(take)
            .ToListAsync(cancellationToken);
    }

    public async Task<decimal> GetNetCashSalesForShiftAsync(
        Guid shiftId,
        CancellationToken cancellationToken = default)
    {
        var invoices = await DbSet
            .AsNoTracking()
            .Include(si => si.Payments)
            .Where(si => !si.IsDeleted && si.ShiftId == shiftId)
            .ToListAsync(cancellationToken);

        decimal netCash = 0m;
        foreach (var inv in invoices)
        {
            var cashPaid = inv.Payments
                .Where(p => p.Method == PaymentMethod.Cash)
                .Sum(p => p.Amount);
            netCash += Math.Max(0, cashPaid - inv.ChangeAmount);
        }

        return netCash;
    }
}
