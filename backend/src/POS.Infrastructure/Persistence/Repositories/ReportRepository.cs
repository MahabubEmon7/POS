using Microsoft.EntityFrameworkCore;
using POS.Application.Common.Interfaces;
using POS.Application.Features.Reports;

namespace POS.Infrastructure.Persistence.Repositories;

public class ReportRepository : IReportRepository
{
    private readonly PosDbContext _context;

    public ReportRepository(PosDbContext context)
    {
        _context = context;
    }

    public async Task<DashboardSummaryDto> GetDashboardSummaryAsync(
        Guid branchId,
        int days = 30,
        CancellationToken cancellationToken = default)
    {
        var nowUtc = DateTime.UtcNow;
        var todayStart = nowUtc.Date;
        var periodStart = nowUtc.Date.AddDays(-Math.Max(1, days) + 1);

        var periodInvoices = await _context.SalesInvoices
            .AsNoTracking()
            .Where(i => !i.IsDeleted && i.BranchId == branchId && i.SoldAtUtc >= periodStart)
            .Select(i => new { i.Id, i.SoldAtUtc, i.TotalAmount })
            .ToListAsync(cancellationToken);

        var todaySales = periodInvoices
            .Where(i => i.SoldAtUtc >= todayStart)
            .Sum(i => i.TotalAmount);
        var todayCount = periodInvoices.Count(i => i.SoldAtUtc >= todayStart);
        var periodSales = periodInvoices.Sum(i => i.TotalAmount);

        var invoiceIds = periodInvoices.Select(i => i.Id).ToList();

        var branchStockMap = await _context.BranchStocks
            .AsNoTracking()
            .Where(bs => !bs.IsDeleted && bs.BranchId == branchId)
            .ToDictionaryAsync(bs => bs.ProductId, cancellationToken);

        var soldItems = await _context.SalesInvoiceItems
            .AsNoTracking()
            .Where(it => invoiceIds.Contains(it.SalesInvoiceId))
            .Join(
                _context.Products.AsNoTracking().Include(p => p.Unit),
                it => it.ProductId,
                p => p.Id,
                (it, p) => new
                {
                    it.ProductId,
                    it.ProductName,
                    it.Sku,
                    it.Quantity,
                    it.LineTotal,
                    Cost = p.CostPrice * it.Quantity,
                    UnitShortName = p.Unit.ShortName
                })
            .ToListAsync(cancellationToken);

        var estimatedProfit = soldItems.Sum(x => x.LineTotal - x.Cost);

        // Last 12 months monthly sales & profit breakdown
        var yearStart = new DateTime(nowUtc.Year, nowUtc.Month, 1, 0, 0, 0, DateTimeKind.Utc).AddMonths(-11);
        var yearInvoices = await _context.SalesInvoices
            .AsNoTracking()
            .Where(i => !i.IsDeleted && i.BranchId == branchId && i.SoldAtUtc >= yearStart)
            .Select(i => new { i.Id, i.SoldAtUtc, i.TotalAmount })
            .ToListAsync(cancellationToken);

        var yearInvoiceIds = yearInvoices.Select(i => i.Id).ToList();
        var yearCostsByInvoice = await _context.SalesInvoiceItems
            .AsNoTracking()
            .Where(it => yearInvoiceIds.Contains(it.SalesInvoiceId))
            .Join(
                _context.Products.AsNoTracking(),
                it => it.ProductId,
                p => p.Id,
                (it, p) => new { it.SalesInvoiceId, Profit = it.LineTotal - (p.CostPrice * it.Quantity) })
            .GroupBy(x => x.SalesInvoiceId)
            .Select(g => new { InvoiceId = g.Key, Profit = g.Sum(x => x.Profit) })
            .ToDictionaryAsync(x => x.InvoiceId, x => x.Profit, cancellationToken);

        var monthlySales = yearInvoices
            .GroupBy(i => new { i.SoldAtUtc.Year, i.SoldAtUtc.Month })
            .OrderByDescending(g => g.Key.Year)
            .ThenByDescending(g => g.Key.Month)
            .Select(g => new MonthlySalesPointDto(
                g.Key.Year,
                g.Key.Month,
                new DateTime(g.Key.Year, g.Key.Month, 1).ToString("MMM yyyy"),
                g.Count(),
                g.Sum(x => x.TotalAmount),
                g.Sum(x => yearCostsByInvoice.GetValueOrDefault(x.Id, 0m))))
            .ToList();

        var periodReturns = await _context.SalesReturns
            .AsNoTracking()
            .Where(r => !r.IsDeleted && r.BranchId == branchId && r.ReturnedAtUtc >= periodStart)
            .SumAsync(r => r.TotalRefundAmount, cancellationToken);

        var totalDue = await _context.Customers
            .AsNoTracking()
            .Where(c => !c.IsDeleted && c.CurrentDue > 0)
            .SumAsync(c => c.CurrentDue, cancellationToken);

        var lowStockCount = branchStockMap.Values.Count(bs => bs.StockQuantity <= bs.ReorderLevel);

        var dailySales = periodInvoices
            .GroupBy(i => i.SoldAtUtc.Date)
            .OrderByDescending(g => g.Key)
            .Take(14)
            .Select(g => new DailySalesPointDto(g.Key, g.Count(), g.Sum(x => x.TotalAmount)))
            .ToList();

        var topProducts = soldItems
            .GroupBy(x => new { x.ProductId, x.ProductName, x.Sku, x.UnitShortName })
            .Select(g => new TopProductDto(
                g.Key.ProductId,
                g.Key.ProductName,
                g.Key.Sku,
                g.Sum(x => x.Quantity),
                g.Sum(x => x.LineTotal),
                branchStockMap.GetValueOrDefault(g.Key.ProductId)?.StockQuantity ?? 0m,
                g.Key.UnitShortName))
            .OrderByDescending(t => t.QuantitySold)
            .Take(50)
            .ToList();

        return new DashboardSummaryDto(
            todaySales,
            todayCount,
            periodSales,
            estimatedProfit,
            periodReturns,
            totalDue,
            lowStockCount,
            dailySales,
            monthlySales,
            topProducts);
    }

    public async Task<IReadOnlyList<ZReportShiftDto>> GetZReportShiftsAsync(
        Guid branchId,
        int take = 30,
        CancellationToken cancellationToken = default)
    {
        return await _context.Shifts
            .AsNoTracking()
            .Where(s => !s.IsDeleted && s.BranchId == branchId)
            .OrderByDescending(s => s.OpenedAtUtc)
            .Take(take)
            .Select(s => new ZReportShiftDto(
                s.Id,
                s.CounterName,
                s.CashierUser.FullName,
                s.Status.ToString(),
                s.OpenedAtUtc,
                s.ClosedAtUtc,
                s.OpeningCash,
                s.ExpectedCash,
                s.ClosingCash,
                s.CashDifference,
                s.SalesInvoices.Count(i => !i.IsDeleted),
                s.SalesInvoices.Where(i => !i.IsDeleted).Sum(i => i.TotalAmount)))
            .ToListAsync(cancellationToken);
    }
}
